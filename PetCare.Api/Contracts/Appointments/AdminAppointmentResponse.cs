using PetCare.Api.Enums;

namespace PetCare.Api.Contracts.Appointments;

public record AdminAppointmentResponse(
    Guid Id,
    string CustomerId,
    string CustomerName,
    string? CustomerEmail,
    Guid PetId,
    string PetName,
    Guid ServiceId,
    string ServiceName,
    DateTime StartAt,
    DateTime EndAt,
    decimal Price,
    int DurationMinutes,
    AppointmentStatus Status,
    DateTime? HoldExpiresAt,
    DateTime CreatedAt
);
