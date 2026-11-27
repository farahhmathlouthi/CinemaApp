using CinemaApp.Data;
using CinemaApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Controllers;

public class CustomerController : Controller
{
    private readonly RentalDbContext _rentals;
    public CustomerController(RentalDbContext rentals) => _rentals = rentals;

    public async Task<IActionResult> Index()
        => View(await _rentals.Customers.AsNoTracking().OrderBy(c => c.Name).ToListAsync());

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Customer customer)
    {
        if (!ModelState.IsValid) return View(customer);
        _rentals.Customers.Add(customer);
        await _rentals.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
