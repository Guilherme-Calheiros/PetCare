namespace PetCare.Api.Contracts.Availability;

public record AvailabilityResponse(
    DateTime StartAt,
    DateTime EndAt
);