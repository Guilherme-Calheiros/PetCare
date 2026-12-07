using PetCare.Api.Enums;

namespace PetCare.Api.Contracts.Pets;

public record CreatePetRequest(
    string Name,
    PetSpecies Species,
    string? Breed,
    PetSize Size,
    decimal? Weight,
    string? Observations
);