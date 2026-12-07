using PetCare.Api.Enums;

namespace PetCare.Api.Contracts.Appointments;

public record AppointmentResponse(
    Guid Id,
    Guid PetId,
    Guid ServiceId,
    DateTime StartAt,
    DateTime EndAt,
    decimal Price,
    int DurationMinutes,
    AppointmentStatus Status,
    DateTime? HoldExpiresAt,
    DateTime CreatedAt
);
