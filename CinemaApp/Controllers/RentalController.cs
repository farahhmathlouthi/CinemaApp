using CinemaApp.Data;
using CinemaApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Controllers;

public class RentalController : Controller
{
    private readonly ApplicationDbContext _catalog;   // CinemaDb
    private readonly RentalDbContext _rentals;        // CinemaRentalDb

    public RentalController(ApplicationDbContext catalog, RentalDbContext rentals)
    {
        _catalog = catalog;
        _rentals = rentals;
    }

    public async Task<IActionResult> Index()
    {
        var rentals = await _rentals.Rentals.AsNoTracking()
            .Include(r => r.Customer)
            .OrderByDescending(r => r.RentedAt)
            .ToListAsync();

        // Pas de jointure possible entre deux bases : on charge les films à part
        var movieIds = rentals.Select(r => r.MovieId).Distinct().ToList();
        var movieNames = await _catalog.Movies.AsNoTracking()
            .Where(m => movieIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        var items = rentals.Select(r => new RentalListItem
        {
            RentalId = r.Id,
            MovieName = movieNames.GetValueOrDefault(r.MovieId, "(film supprimé)"),
            CustomerName = r.Customer?.Name ?? "",
            RentedAt = r.RentedAt
        }).ToList();

        return View(items);
    }

    public async Task<IActionResult> Create()
    {
        await LoadListsAsync();
        return View(new RentalCreateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RentalCreateViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            await LoadListsAsync();
            return View(vm);
        }

        var movie = await _catalog.Movies.FindAsync(vm.MovieId);
        if (movie is null || !movie.IsAvailable)
        {
            ModelState.AddModelError(nameof(vm.MovieId), "Film indisponible.");
            await LoadListsAsync();
            return View(vm);
        }

        if (!await _rentals.Customers.AnyAsync(c => c.Id == vm.CustomerId))
        {
            ModelState.AddModelError(nameof(vm.CustomerId), "Client introuvable.");
            await LoadListsAsync();
            return View(vm);
        }

        // 1) écriture dans la base de location
        var rental = new Rental
        {
            MovieId = movie.Id,
            CustomerId = vm.CustomerId!.Value,
            RentedAt = DateTime.UtcNow
        };
        _rentals.Rentals.Add(rental);
        await _rentals.SaveChangesAsync();

        // 2) écriture dans la base du catalogue (autre base = autre transaction)
        try
        {
            movie.IsAvailable = false;
            await _catalog.SaveChangesAsync();
        }
        catch
        {
            // compensation : annuler la location si la 2e écriture échoue
            _rentals.Rentals.Remove(rental);
            await _rentals.SaveChangesAsync();
            throw;
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task LoadListsAsync()
    {
        var movies = await _catalog.Movies.AsNoTracking()
            .Where(m => m.IsAvailable).OrderBy(m => m.Name).ToListAsync();
        var customers = await _rentals.Customers.AsNoTracking()
            .OrderBy(c => c.Name).ToListAsync();

        ViewBag.Movies = new SelectList(movies, "Id", "Name");
        ViewBag.Customers = new SelectList(customers, "Id", "Name");
    }
}
