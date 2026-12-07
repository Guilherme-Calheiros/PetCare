namespace PetCare.Api.Contracts.Services;

public record CreateServiceRequest(
    string Name,
    string? Description,
    List<ServicePriceRequest> Prices
);
