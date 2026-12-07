using PetCare.Api.Enums;

namespace PetCare.Api.Models;

public class ServicePrice
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ServiceId { get; set; }
    public Service Service { get; set; } = null!;
    public PetSize PetSize { get; set; }
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; }
}