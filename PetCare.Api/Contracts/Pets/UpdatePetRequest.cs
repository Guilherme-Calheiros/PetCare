using PetCare.Api.Enums;

namespace PetCare.Api.Contracts.Pets;

public record UpdatePetRequest(
    string Name,
    PetSpecies Species,
    string? Breed,
    PetSize Size,
    decimal? Weight,
    string? Observations
);