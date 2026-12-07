using PetCare.Api.Enums;

namespace PetCare.Api.Contracts.Pets;

public record PetResponse(
    Guid Id,
    string Name,
    PetSpecies Species,
    string? Breed,
    PetSize Size,
    decimal? Weight,
    string? Observations,
    DateTime CreatedAt
);