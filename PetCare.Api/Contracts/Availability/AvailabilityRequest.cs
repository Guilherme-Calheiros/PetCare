namespace PetCare.Api.Contracts.Availability;

public record AvailabilityRequest(
    Guid ServiceId,
    Guid PetId,
    int Year,
    int Month
);