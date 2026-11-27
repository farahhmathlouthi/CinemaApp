using CinemaApp.Data;
using CinemaApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Controllers;

public class MovieController : Controller
{
    private readonly ApplicationDbContext _db;
    public MovieController(ApplicationDbContext db) => _db = db;

    // ---------- INDEX : Include + tri + pagination ----------
    public async Task<IActionResult> Index(
        string? sortOrder, int page = 1, int pageSize = 5)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 5;
        if (pageSize > 50) pageSize = 50;

        ViewData["CurrentSort"] = sortOrder;
        ViewData["NameSort"] = string.IsNullOrEmpty(sortOrder) ? "name_desc" : "";
        ViewData["GenreSort"] = sortOrder == "genre" ? "genre_desc" : "genre";
        ViewData["PageSize"] = pageSize;

        var movies = _db.Movies.Include(m => m.Genre).AsNoTracking();

        movies = sortOrder switch
        {
            "name_desc"  => movies.OrderByDescending(m => m.Name),
            "genre"      => movies.OrderBy(m => m.Genre!.Name),
            "genre_desc" => movies.OrderByDescending(m => m.Genre!.Name),
            _            => movies.OrderBy(m => m.Name)
        };

        var model = await PaginatedList<Movie>.CreateAsync(movies, page, pageSize);
        return View(model);
    }

    // ---------- DETAILS ----------
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null) return NotFound();
        var movie = await _db.Movies.Include(m => m.Genre).AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == id);
        return movie is null ? NotFound() : View(movie);
    }

    // ---------- CREATE ----------
    public async Task<IActionResult> Create()
    {
        await LoadGenresAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,GenreId,IsAvailable")] Movie movie)
    {
        if (!await _db.Genres.AnyAsync(g => g.Id == movie.GenreId))
            ModelState.AddModelError(nameof(Movie.GenreId), "Genre invalide.");

        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // ---------- EDIT ----------
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();
        var movie = await _db.Movies.FindAsync(id);
        if (movie is null) return NotFound();
        await LoadGenresAsync(movie.GenreId);
        return View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, [Bind("Id,Name,GenreId,IsAvailable")] Movie movie)
    {
        if (id != movie.Id) return NotFound();

        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        try
        {
            _db.Update(movie);
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _db.Movies.AnyAsync(m => m.Id == id)) return NotFound();
            throw;
        }
        return RedirectToAction(nameof(Index));
    }

    // ---------- DELETE : confirmation (GET) puis suppression (POST) ----------
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null) return NotFound();
        var movie = await _db.Movies.Include(m => m.Genre).AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == id);
        return movie is null ? NotFound() : View(movie);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie is not null)
        {
            _db.Movies.Remove(movie);
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    // ---------- Liste déroulante des genres ----------
    private async Task LoadGenresAsync(int? selectedId = null)
    {
        var genres = await _db.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync();
        ViewBag.Genres = new SelectList(genres, "Id", "Name", selectedId);
    }
}
