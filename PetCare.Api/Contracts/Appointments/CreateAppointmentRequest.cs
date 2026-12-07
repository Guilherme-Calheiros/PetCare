namespace PetCare.Api.Contracts.Appointments;

public record CreateAppointmentRequest(
    Guid ServiceId,
    Guid PetId,
    DateTime StartAt
);
