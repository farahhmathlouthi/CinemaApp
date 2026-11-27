namespace CinemaApp.Models;

public class Rental
{
    public int Id { get; set; }
    public int MovieId { get; set; }          // pas de FK : Movie est dans une autre base
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public DateTime RentedAt { get; set; } = DateTime.UtcNow;
}
