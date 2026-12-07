namespace PetCare.Api.Contracts.Availability;

public record AvailableDayResponse(
    DateOnly Date,
    List<AvailabilityResponse> AvailableSlots
);