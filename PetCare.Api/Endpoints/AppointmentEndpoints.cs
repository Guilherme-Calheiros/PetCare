using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PetCare.Api.Contracts.Appointments;
using PetCare.Api.Data;
using PetCare.Api.Enums;
using PetCare.Api.Models;

namespace PetCare.Api.Endpoints;

public static class AppointmentEndpoints
{
    public static void MapAppointmentEndpoints(this WebApplication app)
    {
        var appointments = app.MapGroup("/appointments")
            .WithTags("Appointments")
            .RequireAuthorization();

        var adminAppointments = app.MapGroup("/admin/appointments")
            .WithTags("Appointments - Admin")
            .RequireAuthorization(policy => policy.RequireRole("Admin"));

        appointments.MapGet("", async (
            ClaimsPrincipal user,
            PetCareContext context) =>
        {
            var customerId = user.FindFirstValue(
                ClaimTypes.NameIdentifier
            );

            if (customerId is null)
                return Results.Unauthorized();

            var customerAppointments = await context.Appointments
                .AsNoTracking()
                .Where(a => a.CustomerId == customerId)
                .OrderByDescending(a => a.StartAt)
                .Select(a => new AppointmentResponse(
                    a.Id,
                    a.PetId,
                    a.ServiceId,
                    a.StartAt,
                    a.EndAt,
                    a.Price,
                    a.DurationMinutes,
                    a.Status,
                    a.HoldExpiresAt,
                    a.CreatedAt
                ))
                .ToListAsync();

            return Results.Ok(customerAppointments);
        });

        appointments.MapGet("{appointmentId:guid}", async (
            [FromRoute] Guid appointmentId,
            ClaimsPrincipal user,
            PetCareContext context) =>
        {
            var customerId = user.FindFirstValue(
                ClaimTypes.NameIdentifier
            );

            if (customerId is null)
                return Results.Unauthorized();

            var appointment = await context.Appointments
                .AsNoTracking()
                .Where(a =>
                    a.Id == appointmentId &&
                    a.CustomerId == customerId
                )
                .Select(a => new AppointmentResponse(
                    a.Id,
                    a.PetId,
                    a.ServiceId,
                    a.StartAt,
                    a.EndAt,
                    a.Price,
                    a.DurationMinutes,
                    a.Status,
                    a.HoldExpiresAt,
                    a.CreatedAt
                ))
                .FirstOrDefaultAsync();

            if (appointment is null)
                return Results.NotFound();

            return Results.Ok(appointment);
        });

        appointments.MapPost("", async (
            CreateAppointmentRequest request,
            ClaimsPrincipal user,
            PetCareContext context) =>
        {
            try
            {
                if (request.StartAt.Kind != DateTimeKind.Unspecified)
                {
                    return Results.BadRequest(new
                    {
                        message = "Informe o horário local sem fuso horário."
                    });
                }

                var now = DateTime.Now;
                var utcNow = DateTime.UtcNow;

                if (request.StartAt <= now)
                {
                    return Results.BadRequest(new
                    {
                        message = "Não é possível agendar um horário que já passou."
                    });
                }

                var customerId = user.FindFirstValue(
                    ClaimTypes.NameIdentifier
                );

                if (customerId is null)
                    return Results.Unauthorized();

                await using var transaction =
                    await context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable
                    );

                var service = await context.Services
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s =>
                        s.Id == request.ServiceId &&
                        s.IsActive
                    );

                if (service is null)
                {
                    return Results.NotFound(new
                    {
                        message = "Serviço não encontrado."
                    });
                }

                var pet = await context.Pets
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p =>
                        p.Id == request.PetId &&
                        p.OwnerId == customerId
                    );

                if (pet is null)
                {
                    return Results.NotFound(new
                    {
                        message = "Pet não encontrado."
                    });
                }

                var servicePrice = await context.ServicePrices
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p =>
                        p.ServiceId == service.Id &&
                        p.PetSize == pet.Size
                    );

                if (servicePrice is null)
                {
                    return Results.BadRequest(new
                    {
                        message = "Não há preço configurado para o porte deste pet."
                    });
                }

                var startAt = request.StartAt;
                var endAt = startAt.AddMinutes(
                    servicePrice.DurationMinutes
                );

                var date = DateOnly.FromDateTime(startAt);
                var dayOfWeek = date.DayOfWeek;

                var businessHours = await context.BusinessHours
                    .AsNoTracking()
                    .FirstOrDefaultAsync(h =>
                        h.DayOfWeek == dayOfWeek
                    );

                if (businessHours is null ||
                    businessHours.IsClosed ||
                    businessHours.OpeningTime is null ||
                    businessHours.ClosingTime is null)
                {
                    return Results.BadRequest(new
                    {
                        message = "Não há atendimento disponível neste dia."
                    });
                }

                var openingAt = date.ToDateTime(
                    businessHours.OpeningTime.Value
                );

                var closingAt = date.ToDateTime(
                    businessHours.ClosingTime.Value
                );

                if (startAt < openingAt || endAt > closingAt)
                {
                    return Results.BadRequest(new
                    {
                        message = "O horário escolhido está fora do expediente."
                    });
                }

                var minutesFromOpening = (startAt - openingAt).TotalMinutes;

                if (minutesFromOpening % 30 != 0)
                {
                    return Results.BadRequest(new
                    {
                        message = "O horário deve começar em um intervalo de 30 minutos."
                    });
                }

                var hasSpecificBlock = await context.ScheduleBlocks
                    .AsNoTracking()
                    .AnyAsync(s =>
                        !s.IsRecurring &&
                        s.StartAt.HasValue &&
                        s.EndAt.HasValue &&
                        s.StartAt.Value < endAt &&
                        s.EndAt.Value > startAt
                    );

                if (hasSpecificBlock)
                {
                    return Results.Conflict(new
                    {
                        message = "O horário escolhido está bloqueado."
                    });
                }

                var recurringBlocks = await context.ScheduleBlocks
                    .AsNoTracking()
                    .Where(s =>
                        s.IsRecurring &&
                        s.DayOfWeek == dayOfWeek &&
                        s.StartTime.HasValue &&
                        s.EndTime.HasValue
                    )
                    .ToListAsync();

                var hasRecurringBlock = recurringBlocks.Any(s =>
                {
                    var blockStart = date.ToDateTime(
                        s.StartTime!.Value
                    );

                    var blockEnd = date.ToDateTime(
                        s.EndTime!.Value
                    );

                    return startAt < blockEnd &&
                           endAt > blockStart;
                });

                if (hasRecurringBlock)
                {
                    return Results.Conflict(new
                    {
                        message = "O horário escolhido está bloqueado."
                    });
                }

                var hasAppointment = await context.Appointments
                    .AnyAsync(a =>
                        a.StartAt < endAt &&
                        a.EndAt > startAt &&
                        (
                            a.Status == AppointmentStatus.Confirmed ||
                            (
                                a.Status == AppointmentStatus.PendingPayment &&
                                a.HoldExpiresAt.HasValue &&
                                a.HoldExpiresAt.Value > utcNow
                            )
                        )
                    );

                if (hasAppointment)
                {
                    return Results.Conflict(new
                    {
                        message = "Este horário acabou de ser reservado. Escolha outro horário."
                    });
                }

                var appointment = new Appointment
                {
                    CustomerId = customerId,
                    PetId = pet.Id,
                    ServiceId = service.Id,
                    StartAt = startAt,
                    EndAt = endAt,
                    Price = servicePrice.Price,
                    DurationMinutes = servicePrice.DurationMinutes,
                    Status = AppointmentStatus.PendingPayment,
                    HoldExpiresAt = utcNow.AddMinutes(15),
                    CreatedAt = utcNow
                };

                context.Appointments.Add(appointment);

                await context.SaveChangesAsync();
                await transaction.CommitAsync();

                var response = new AppointmentResponse(
                    appointment.Id,
                    appointment.PetId,
                    appointment.ServiceId,
                    appointment.StartAt,
                    appointment.EndAt,
                    appointment.Price,
                    appointment.DurationMinutes,
                    appointment.Status,
                    appointment.HoldExpiresAt,
                    appointment.CreatedAt
                );

                return Results.Created(
                    $"/appointments/{appointment.Id}",
                    response
                );
            }
            catch (PostgresException ex)
                when (ex.SqlState == "40001")
            {
                return Results.Conflict(new
                {
                    message = "Não foi possível reservar este horário porque ele foi disputado por outra solicitação. Tente novamente."
                });
            }
        });

        appointments.MapDelete("{appointmentId:guid}", async (
            [FromRoute] Guid appointmentId,
            ClaimsPrincipal user,
            PetCareContext context) =>
        {
            var customerId = user.FindFirstValue(
                ClaimTypes.NameIdentifier
            );

            if (customerId is null)
                return Results.Unauthorized();

            var appointment = await context.Appointments
                .FirstOrDefaultAsync(a =>
                    a.Id == appointmentId &&
                    a.CustomerId == customerId
                );

            if (appointment is null)
                return Results.NotFound();

            if (appointment.Status != AppointmentStatus.PendingPayment &&
                appointment.Status != AppointmentStatus.Confirmed)
            {
                return Results.BadRequest(new
                {
                    message = "Este agendamento não pode ser cancelado."
                });
            }

            if (appointment.StartAt <= DateTime.Now)
            {
                return Results.BadRequest(new
                {
                    message = "Não é possível cancelar um agendamento que já começou."
                });
            }

            appointment.Status = AppointmentStatus.Cancelled;

            await context.SaveChangesAsync();

            return Results.NoContent();
        });

        adminAppointments.MapGet("", async (
            [FromQuery] int year,
            [FromQuery] int month,
            PetCareContext context) =>
        {
            if (year < 1 || year > 9998 || month < 1 || month > 12)
            {
                return Results.BadRequest(new
                {
                    message = "Informe um ano e mês válidos."
                });
            }

            var monthStart = new DateTime(year, month, 1);
            var nextMonth = monthStart.AddMonths(1);

            var appointments = await context.Appointments
                .AsNoTracking()
                .Where(a =>
                    a.StartAt >= monthStart &&
                    a.StartAt < nextMonth
                )
                .OrderBy(a => a.StartAt)
                .Select(a => new AdminAppointmentResponse(
                    a.Id,
                    a.CustomerId,
                    a.Customer.Name,
                    a.Customer.Email,
                    a.PetId,
                    a.Pet.Name,
                    a.ServiceId,
                    a.Service.Name,
                    a.StartAt,
                    a.EndAt,
                    a.Price,
                    a.DurationMinutes,
                    a.Status,
                    a.HoldExpiresAt,
                    a.CreatedAt
                ))
                .ToListAsync();

            return Results.Ok(appointments);
        });

        adminAppointments.MapGet("{appointmentId:guid}", async (
            [FromRoute] Guid appointmentId,
            PetCareContext context) =>
        {
            var appointment = await context.Appointments
                .AsNoTracking()
                .Where(a => a.Id == appointmentId)
                .Select(a => new AdminAppointmentResponse(
                    a.Id,
                    a.CustomerId,
                    a.Customer.Name,
                    a.Customer.Email,
                    a.PetId,
                    a.Pet.Name,
                    a.ServiceId,
                    a.Service.Name,
                    a.StartAt,
                    a.EndAt,
                    a.Price,
                    a.DurationMinutes,
                    a.Status,
                    a.HoldExpiresAt,
                    a.CreatedAt
                ))
                .FirstOrDefaultAsync();

            if (appointment is null)
                return Results.NotFound();

            return Results.Ok(appointment);
        });
    }
}
