using PetCare.Api.Enums;

namespace PetCare.Api.Contracts.Services;

public record ServiceResponse(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    List<ServicePriceResponse> Prices
);

public record ServicePriceResponse(
    Guid Id,
    PetSize PetSize,
    decimal Price,
    int DurationMinutes
);
