using System.ComponentModel.DataAnnotations;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace CinemaApp.Models;

public class Review
{
    [BsonId, BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public int MovieId { get; set; }

    [Required(ErrorMessage = "Auteur obligatoire.")]
    public string Author { get; set; } = string.Empty;

    [Range(1, 5, ErrorMessage = "La note doit être entre 1 et 5.")]
    public int Rating { get; set; } = 5;

    public string? Comment { get; set; }

    public List<string> Tags { get; set; } = new();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Champs libres non prévus dans la classe : schéma flexible
    [BsonExtraElements]
    public BsonDocument? Extra { get; set; }
}
