using CinemaApp.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace CinemaApp.Services;

public class MongoSettings
{
    public string ConnectionString { get; set; } = "mongodb://localhost:27017";
    public string DatabaseName { get; set; } = "CinemaReviews";
    public string ReviewsCollection { get; set; } = "reviews";
}

public class ReviewService
{
    private readonly IMongoCollection<Review> _reviews;

    public ReviewService(IMongoClient client, IOptions<MongoSettings> options)
    {
        var s = options.Value;
        _reviews = client.GetDatabase(s.DatabaseName)
                         .GetCollection<Review>(s.ReviewsCollection);

        // Index sur MovieId (équivalent d'un CREATE INDEX)
        _reviews.Indexes.CreateOne(new CreateIndexModel<Review>(
            Builders<Review>.IndexKeys.Ascending(r => r.MovieId)));
    }

    public async Task<List<Review>> GetByMovieAsync(int movieId)
        => await _reviews.Find(r => r.MovieId == movieId)
                         .SortByDescending(r => r.CreatedAt)
                         .ToListAsync();

    public async Task<double?> GetAverageAsync(int movieId)
    {
        var ratings = await _reviews.Find(r => r.MovieId == movieId)
                                    .Project(r => r.Rating)
                                    .ToListAsync();
        return ratings.Count == 0 ? null : ratings.Average();
    }

    public Task CreateAsync(Review review) => _reviews.InsertOneAsync(review);

    public Task DeleteAsync(string id) => _reviews.DeleteOneAsync(r => r.Id == id);
}
