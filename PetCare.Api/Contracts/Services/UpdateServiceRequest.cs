namespace PetCare.Api.Contracts.Services;

public record UpdateServiceRequest(
    string Name,
    string? Description,
    List<ServicePriceRequest> Prices
);
