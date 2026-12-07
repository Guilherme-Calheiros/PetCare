using PetCare.Api.Enums;

namespace PetCare.Api.Contracts.Payments;

public record CreatePaymentResponse(
    Guid PaymentId,
    Guid AppointmentId,
    PaymentStatus Status,
    string CheckoutUrl
);
