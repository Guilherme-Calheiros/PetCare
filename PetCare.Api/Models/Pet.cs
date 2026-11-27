using PetCare.Api.Enums;

namespace PetCare.Api.Models;

public class Pet
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser Owner { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public PetSpecies Species { get; set; }
    public string? Breed { get; set; }
    public PetSize Size { get; set; }

    public decimal? Weight { get; set; }
    public string? Observations { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}