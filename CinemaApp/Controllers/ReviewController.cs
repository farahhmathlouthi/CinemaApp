using CinemaApp.Data;
using CinemaApp.Models;
using CinemaApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Controllers;

public class ReviewController : Controller
{
    private readonly ReviewService _reviews;          // MongoDB
    private readonly ApplicationDbContext _catalog;   // SQL Server

    public ReviewController(ReviewService reviews, ApplicationDbContext catalog)
    {
        _reviews = reviews;
        _catalog = catalog;
    }

    public async Task<IActionResult> Index(int movieId)
    {
        var movie = await _catalog.Movies.AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == movieId);
        if (movie is null) return NotFound();

        ViewData["Movie"] = movie;
        ViewData["Average"] = await _reviews.GetAverageAsync(movieId);
        return View(await _reviews.GetByMovieAsync(movieId));
    }

    public async Task<IActionResult> Create(int movieId)
    {
        if (!await _catalog.Movies.AnyAsync(m => m.Id == movieId)) return NotFound();
        return View(new Review { MovieId = movieId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("MovieId,Author,Rating,Comment")] Review review, string? tags)
    {
        if (!await _catalog.Movies.AnyAsync(m => m.Id == review.MovieId))
            return NotFound();
        if (!ModelState.IsValid) return View(review);

        review.Tags = (tags ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries
                      | StringSplitOptions.TrimEntries)
            .ToList();
        review.CreatedAt = DateTime.UtcNow;

        await _reviews.CreateAsync(review);
        return RedirectToAction(nameof(Index), new { movieId = review.MovieId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id, int movieId)
    {
        await _reviews.DeleteAsync(id);
        return RedirectToAction(nameof(Index), new { movieId });
    }
}
