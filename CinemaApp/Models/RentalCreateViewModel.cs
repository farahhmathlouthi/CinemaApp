using System.ComponentModel.DataAnnotations;

namespace CinemaApp.Models;

public class RentalCreateViewModel
{
    [Required(ErrorMessage = "Choisissez un film.")]
    public int? MovieId { get; set; }

    [Required(ErrorMessage = "Choisissez un client.")]
    public int? CustomerId { get; set; }
}
