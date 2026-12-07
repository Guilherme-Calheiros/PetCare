using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PetCare.Api.Contracts.MercadoPago;
using PetCare.Api.Contracts.Payments;
using PetCare.Api.Data;
using PetCare.Api.Enums;
using PetCare.Api.Models;
using PetCare.Api.Services;
using Microsoft.Extensions.Logging;

namespace PetCare.Api.Endpoints;

public static class PaymentEndpoints
{
    public static void MapPaymentEndpoint(this WebApplication app)
    {
        var payments = app.MapGroup(
            "/appointments/{appointmentId:guid}/payments"
        )
        .WithTags("Payments")
        .RequireAuthorization();

        payments.MapPost("", async (
            [FromRoute] Guid appointmentId,
            ClaimsPrincipal user,
            PetCareContext context,
            [FromServices] MercadoPagoService mercadoPagoService,
            [FromServices] ILoggerFactory loggerFactory) =>
        {
            var logger = loggerFactory.CreateLogger("PaymentEndpoints");
            var customerId = user.FindFirstValue(ClaimTypes.NameIdentifier);

            if (customerId is null)
                return Results.Unauthorized();

            var utcNow = DateTime.UtcNow;

            Appointment? appointment;
            Payment? payment;

            try
            {
                await using var transaction =
                    await context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable
                    );

                appointment = await context.Appointments
                    .Include(a => a.Service)
                    .Include(a => a.Customer)
                    .FirstOrDefaultAsync(a =>
                        a.Id == appointmentId &&
                        a.CustomerId == customerId
                    );

                if (appointment is null)
                    return Results.NotFound(new
                    {
                        message = "Agendamento não encontrado."
                    });

                if (appointment.Status != AppointmentStatus.PendingPayment)
                    return Results.Conflict(new
                    {
                        message = "Este agendamento não está aguardando pagamento."
                    });

                if (!appointment.HoldExpiresAt.HasValue ||
                   appointment.HoldExpiresAt.Value <= utcNow)
                {
                    return Results.Conflict(new
                    {
                        message = "A reserva deste horário expirou."
                    });
                }

                if (string.IsNullOrWhiteSpace(appointment.Customer.Email))
                    return Results.BadRequest(new
                    {
                        message = "O cliente não possui um e-mail cadastrado."
                    });

                payment = await context.Payments
                    .Where(p =>
                        p.AppointmentId == appointment.Id &&
                        p.Status == PaymentStatus.Pending
                    )
                    .OrderByDescending(p => p.CreatedAt)
                    .FirstOrDefaultAsync();

                if (payment is not null &&
                    !string.IsNullOrWhiteSpace(payment.CheckoutUrl))
                {
                    return Results.Ok(new CreatePaymentResponse(
                        payment.Id,
                        appointment.Id,
                        payment.Status,
                        payment.CheckoutUrl
                    ));
                }

                if (payment is null)
                {
                    payment = new Payment
                    {
                        AppointmentId = appointment.Id,
                        Amount = appointment.Price,
                        Currency = "BRL",
                        Status = PaymentStatus.Pending,
                        CreatedAt = utcNow
                    };

                    context.Payments.Add(payment);

                    await context.SaveChangesAsync();
                }

                await transaction.CommitAsync();
            }
            catch (PostgresException ex)
                when (ex.SqlState == "40001")
            {
                return Results.Conflict(new
                {
                    message = "Outra solicitação de pagamento está sendo processada. Tente novamente."
                });
            }

            MercadoPagoOrderResult order;

            try
            {
                order = await mercadoPagoService.CreateOrderAsync(
                    payment.Id,
                    payment.Amount,
                    appointment.Service.Name,
                    appointment.Customer.Email!,
                    appointment.HoldExpiresAt!.Value
                );
            }
            catch (Exception ex) when (
                ex is HttpRequestException ||
                ex is InvalidOperationException
            )
            {
                logger.LogError(
                    ex,
                    "Erro ao criar Order para o Payment {PaymentId}",
                    payment.Id
                );

                return Results.Problem(
                    title: "Não foi possível iniciar o pagamento.",
                    statusCode: StatusCodes.Status502BadGateway
                );
            }

            payment.MercadoPagoOrderId = order.OrderId;
            payment.CheckoutUrl = order.CheckoutUrl;
            payment.UpdatedAt = DateTime.UtcNow;

            try
            {
                await context.SaveChangesAsync();
            }
            catch (Exception ex) when (
                ex is HttpRequestException ||
                ex is InvalidOperationException
            )
            {
                logger.LogError(
                    ex,
                    "Erro ao salvar os dados da Order para o Payment {PaymentId}",
                    payment.Id
                );

                try
                {
                    await mercadoPagoService.CancelOrderAsync(order.OrderId);
                }
                catch (Exception cancelEx)
                {
                    logger.LogError(
                        cancelEx,
                        "Não foi possível cancelar a Order {OrderId}",
                        order.OrderId
                    );
                }

                return Results.Problem(
                    title: "Não foi possível completar o pagamento.",
                    statusCode: StatusCodes.Status502BadGateway
                );
            }

            return Results.Ok(new CreatePaymentResponse(
                payment.Id,
                appointment.Id,
                payment.Status,
                payment.CheckoutUrl
            ));
        });
    }
}