using Microsoft.EntityFrameworkCore;
using PetCare.Api.Contracts.MercadoPago;
using PetCare.Api.Data;
using PetCare.Api.Enums;

namespace PetCare.Api.Services;

public class WebhookService(
    PetCareContext context
)
{
    public async Task ProcessOrderAsync(MercadoPagoOrderResponse order)
    {
        if (order.Status is "created" or "processing" or "action_required")
        {
            return;
        }

        if (!Guid.TryParse(order.ExternalReference, out var paymentId))
        {
            throw new InvalidOperationException("External reference inválida.");
        }

        var payment = await context.Payments
            .Include(p => p.Appointment)
            .FirstOrDefaultAsync(p =>
                p.Id == paymentId &&
                p.MercadoPagoOrderId == order.Id
            );

        if (payment == null)
        {
            throw new InvalidOperationException("Pagamento não encontrado.");
        }

        switch (order.Status, order.StatusDetail)
        {
            case ("processed", "accredited"):
                if (payment.Status == PaymentStatus.Approved)
                    return;

                payment.Status = PaymentStatus.Approved;
                payment.PaidAt ??= DateTime.UtcNow;

                if (payment.Appointment.Status == AppointmentStatus.PendingPayment)
                {
                    payment.Appointment.Status = AppointmentStatus.Confirmed;
                }

                break;

            case ("failed", "failed"):
                payment.Status = PaymentStatus.Rejected;
                break;

            case ("failed", "expired"):
                payment.Status = PaymentStatus.Expired;
                break;

            case ("canceled", "canceled"):
                payment.Status = PaymentStatus.Cancelled;
                break;

            case ("canceled", "expired"):
                payment.Status = PaymentStatus.Expired;
                break;

            default:
                return;
        }

        payment.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();
    }
}
