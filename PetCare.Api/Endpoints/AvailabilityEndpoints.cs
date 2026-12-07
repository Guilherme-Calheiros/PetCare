using Microsoft.EntityFrameworkCore;
using PetCare.Api.Contracts.Availability;
using PetCare.Api.Data;
using PetCare.Api.Enums;
using System.Security.Claims;

namespace PetCare.Api.Endpoints;

public static class AvailabilityEndpoints
{
    public static void MapAvailabilityEndpoints(this WebApplication app)
    {
        var availability = app.MapGroup("/availability")
            .WithTags("Availability")
            .RequireAuthorization();

        availability.MapGet("", async (
            [AsParameters] AvailabilityRequest request,
            ClaimsPrincipal user,
            PetCareContext context) =>
        {
            var now = DateTime.Now;
            var utcNow = DateTime.UtcNow;
            var today = DateOnly.FromDateTime(now);

            if (request.Month < 1 || request.Month > 12 ||
                request.Year < today.Year ||
                request.Year > today.Year + 50)
            {
                return Results.BadRequest(new
                {
                    message = "Mês ou ano inválido."
                });
            }

            var requestedMonth = new DateOnly(
                request.Year,
                request.Month,
                1
            );

            var currentMonth = new DateOnly(
                today.Year,
                today.Month,
                1
            );

            if (requestedMonth < currentMonth)
            {
                return Results.BadRequest(new
                {
                    message = "Não é possível consultar meses anteriores."
                });
            }

            var customerId = user.FindFirstValue(ClaimTypes.NameIdentifier);

            if (customerId is null)
                return Results.Unauthorized();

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

            var monthStart = requestedMonth.ToDateTime(TimeOnly.MinValue);
            var monthEnd = requestedMonth.AddMonths(1).ToDateTime(TimeOnly.MinValue);

            var businessHours = await context.BusinessHours
                .AsNoTracking()
                .ToListAsync();

            var specificBlocks = await context.ScheduleBlocks
                .AsNoTracking()
                .Where(s =>
                    !s.IsRecurring &&
                    s.StartAt != null &&
                    s.EndAt != null &&
                    s.StartAt < monthEnd &&
                    s.EndAt > monthStart
                )
                .ToListAsync();

            var recurringBlocks = await context.ScheduleBlocks
                .AsNoTracking()
                .Where(s => s.IsRecurring)
                .ToListAsync();

            var appointments = await context.Appointments
                .AsNoTracking()
                .Where(a =>
                    a.StartAt < monthEnd &&
                    a.EndAt > monthStart &&
                    (
                        a.Status == AppointmentStatus.Confirmed ||
                        (
                            a.Status == AppointmentStatus.PendingPayment &&
                            a.HoldExpiresAt > utcNow
                        )
                    )
                )
                .ToListAsync();

            var daysInMonth = DateTime.DaysInMonth(
                request.Year,
                request.Month
            );

            var availableDays = new List<AvailableDayResponse>();

            var startDay = requestedMonth == currentMonth
                ? today.Day
                : 1;

            for (var day = startDay; day <= daysInMonth; day++)
            {
                var date = new DateOnly(
                    request.Year,
                    request.Month,
                    day
                );

                var dayOfWeek = date.DayOfWeek;

                var hours = businessHours.FirstOrDefault(h =>
                    h.DayOfWeek == dayOfWeek
                );

                var availableSlots = new List<AvailabilityResponse>();

                if (hours is null ||
                    hours.IsClosed ||
                    hours.OpeningTime is null ||
                    hours.ClosingTime is null)
                {
                    availableDays.Add(new AvailableDayResponse(
                        date,
                        availableSlots
                    ));

                    continue;
                }

                var openingAt = date.ToDateTime(
                    hours.OpeningTime.Value
                );

                var closingAt = date.ToDateTime(
                    hours.ClosingTime.Value
                );

                var daySpecificBlocks = specificBlocks
                    .Where(s =>
                        s.StartAt!.Value < closingAt &&
                        s.EndAt!.Value > openingAt
                    )
                    .ToList();

                var dayRecurringBlocks = recurringBlocks
                    .Where(s =>
                        s.DayOfWeek == dayOfWeek &&
                        s.StartTime != null &&
                        s.EndTime != null
                    )
                    .ToList();

                var dayAppointments = appointments
                    .Where(a =>
                        a.StartAt < closingAt &&
                        a.EndAt > openingAt
                    )
                    .ToList();

                for (
                    var candidateStart = openingAt;
                    candidateStart.AddMinutes(servicePrice.DurationMinutes) <= closingAt;
                    candidateStart = candidateStart.AddMinutes(30)
                )
                {
                    var candidateEnd = candidateStart.AddMinutes(
                        servicePrice.DurationMinutes
                    );

                    if (date == today && candidateStart <= now)
                        continue;

                    var conflictsWithSpecificBlock = daySpecificBlocks.Any(s =>
                        candidateStart < s.EndAt!.Value &&
                        candidateEnd > s.StartAt!.Value
                    );

                    if (conflictsWithSpecificBlock)
                        continue;

                    var conflictsWithRecurringBlock = dayRecurringBlocks.Any(s =>
                    {
                        var blockStart = date.ToDateTime(s.StartTime!.Value);
                        var blockEnd = date.ToDateTime(s.EndTime!.Value);

                        return candidateStart < blockEnd &&
                               candidateEnd > blockStart;
                    });

                    if (conflictsWithRecurringBlock)
                        continue;

                    var conflictsWithAppointment = dayAppointments.Any(a =>
                        candidateStart < a.EndAt &&
                        candidateEnd > a.StartAt
                    );

                    if (conflictsWithAppointment)
                        continue;

                    availableSlots.Add(new AvailabilityResponse(
                        candidateStart,
                        candidateEnd
                    ));
                }

                availableDays.Add(new AvailableDayResponse(
                    date,
                    availableSlots
                ));
            }

            return Results.Ok(availableDays);
        });
    }
}