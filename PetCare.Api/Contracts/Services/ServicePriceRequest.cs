using PetCare.Api.Enums;

namespace PetCare.Api.Contracts.Services;

public record ServicePriceRequest(
    PetSize PetSize,
    decimal Price,
    int DurationMinutes
);
