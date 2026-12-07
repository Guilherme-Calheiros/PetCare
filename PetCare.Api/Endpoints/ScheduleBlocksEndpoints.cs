using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetCare.Api.Contracts.ScheduleBlocks;
using PetCare.Api.Data;
using PetCare.Api.Models;

namespace PetCare.Api.Endpoints;

public static class ScheduleBlockEndpoints
{
    public static void MapScheduleBlockEndpoints(this WebApplication app)
    {
        var scheduleBlocks = app.MapGroup("/schedule-blocks")
            .WithTags("Schedule Blocks")
            .RequireAuthorization(policy => policy.RequireRole("Admin"));

        scheduleBlocks.MapGet("", async (PetCareContext context) =>
        {
            var blocks = await context.ScheduleBlocks
                .AsNoTracking()
                .OrderBy(s => s.StartAt)
                .Select(s => new ScheduleBlockResponse(
                    s.Id,
                    s.IsRecurring,
                    s.StartAt,
                    s.EndAt,
                    s.DayOfWeek,
                    s.StartTime,
                    s.EndTime,
                    s.Reason,
                    s.CreatedAt
                ))
                .ToListAsync();

            return Results.Ok(blocks);
        });

        scheduleBlocks.MapPost("", async (
            ScheduleBlockRequest request,
            PetCareContext context) =>
        {
            if (request.IsRecurring)
            {
                if (request.StartAt.HasValue ||
                    request.EndAt.HasValue ||
                    !request.DayOfWeek.HasValue ||
                    !Enum.IsDefined(request.DayOfWeek.Value) ||
                    !request.StartTime.HasValue ||
                    !request.EndTime.HasValue ||
                    request.StartTime >= request.EndTime)
                {
                    return Results.BadRequest(new
                    {
                        message = "Informe um dia da semana e um intervalo de horários válido para o bloqueio recorrente."
                    });
                }

                var overlappingRecurring = await context.ScheduleBlocks
                    .AnyAsync(s =>
                        s.IsRecurring &&
                        s.DayOfWeek == request.DayOfWeek &&
                        s.StartTime < request.EndTime &&
                        s.EndTime > request.StartTime
                    );

                if (overlappingRecurring)
                {
                    return Results.Conflict(new
                    {
                        message = "Já existe um bloqueio recorrente nesse intervalo."
                    });
                }
            }
            else
            {
                if (!request.StartAt.HasValue ||
                    !request.EndAt.HasValue ||
                    request.StartAt >= request.EndAt)
                {
                    return Results.BadRequest(new
                    {
                        message = "Informe uma data inicial e final válidas."
                    });
                }

                if (request.StartAt < DateTime.Now)
                {
                    return Results.BadRequest(new
                    {
                        message = "Não é possível criar bloqueios no passado."
                    });
                }

                var overlappingBlock = await context.ScheduleBlocks
                    .AnyAsync(s =>
                        !s.IsRecurring &&
                        s.StartAt < request.EndAt &&
                        s.EndAt > request.StartAt
                    );

                if (overlappingBlock)
                {
                    return Results.Conflict(new
                    {
                        message = "Já existe um bloqueio nesse período."
                    });
                }
            }

            var block = new ScheduleBlock
            {
                IsRecurring = request.IsRecurring,
                StartAt = request.IsRecurring ? null : request.StartAt,
                EndAt = request.IsRecurring ? null : request.EndAt,
                DayOfWeek = request.IsRecurring ? request.DayOfWeek : null,
                StartTime = request.IsRecurring ? request.StartTime : null,
                EndTime = request.IsRecurring ? request.EndTime : null,
                Reason = request.Reason
            };

            context.ScheduleBlocks.Add(block);
            await context.SaveChangesAsync();

            return Results.Created(
                $"/schedule-blocks/{block.Id}",
                new ScheduleBlockResponse(
                    block.Id,
                    block.IsRecurring,
                    block.StartAt,
                    block.EndAt,
                    block.DayOfWeek,
                    block.StartTime,
                    block.EndTime,
                    block.Reason,
                    block.CreatedAt
                )
            );
        });

        scheduleBlocks.MapDelete("{blockId:guid}", async (
            [FromRoute] Guid blockId,
            PetCareContext context) =>
        {
            var block = await context.ScheduleBlocks
                .FirstOrDefaultAsync(s => s.Id == blockId);

            if (block is null)
                return Results.NotFound();

            context.ScheduleBlocks.Remove(block);

            await context.SaveChangesAsync();

            return Results.NoContent();
        });
    }
}