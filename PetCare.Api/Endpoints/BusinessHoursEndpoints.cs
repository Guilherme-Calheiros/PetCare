using Microsoft.EntityFrameworkCore;
using PetCare.Api.Contracts.BusinessHours;
using PetCare.Api.Data;
using PetCare.Api.Models;

namespace PetCare.Api.Endpoints;

public static class BusinessHoursEndpoints
{
    public static void MapBusinessHoursEndpoints(this WebApplication app)
    {
        var businessHours = app.MapGroup("/business-hours")
            .WithTags("Business Hours");

        var admin = businessHours.MapGroup("")
            .RequireAuthorization(policy => policy.RequireRole("Admin"));

        businessHours.MapGet("", async (PetCareContext context) =>
        {
            var hours = await context.BusinessHours
                .AsNoTracking()
                .OrderBy(b => b.DayOfWeek)
                .Select(b => new BusinessHoursResponse(
                    b.Id,
                    b.DayOfWeek,
                    b.OpeningTime,
                    b.ClosingTime,
                    b.IsClosed
                ))
                .ToListAsync();

            return Results.Ok(hours);
        });

        admin.MapPut("", async (
            List<BusinessHoursRequest> request,
            PetCareContext context) =>
        {
            if (request.Count != 7)
            {
                return Results.BadRequest(new
                {
                    message = "É necessário informar os horários dos sete dias da semana."
                });
            }

            if (request.Select(r => r.DayOfWeek).Distinct().Count() != 7)
            {
                return Results.BadRequest(new
                {
                    message = "Não pode haver dias da semana duplicados."
                });
            }

            foreach (var item in request)
            {
                if (!Enum.IsDefined(item.DayOfWeek))
                {
                    return Results.BadRequest(new
                    {
                        message = "Dia da semana inválido."
                    });
                }

                if (!item.IsClosed &&
                    (item.OpeningTime is null ||
                     item.ClosingTime is null ||
                     item.OpeningTime >= item.ClosingTime))
                {
                    return Results.BadRequest(new
                    {
                        message = $"Horário inválido para {item.DayOfWeek}."
                    });
                }
            }

            var existingHours = await context.BusinessHours.ToListAsync();

            context.BusinessHours.RemoveRange(existingHours);

            var newHours = request.Select(item => new BusinessHours
            {
                DayOfWeek = item.DayOfWeek,
                OpeningTime = item.IsClosed ? null : item.OpeningTime,
                ClosingTime = item.IsClosed ? null : item.ClosingTime,
                IsClosed = item.IsClosed
            });

            await context.BusinessHours.AddRangeAsync(newHours);
            await context.SaveChangesAsync();

            return Results.Ok(new
            {
                message = "Horários de funcionamento atualizados com sucesso."
            });
        });
    }
}