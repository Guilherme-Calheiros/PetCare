namespace PetCare.Api.Contracts.ScheduleBlocks;

public record ScheduleBlockResponse(
    Guid Id,
    bool IsRecurring,
    DateTime? StartAt,
    DateTime? EndAt,
    DayOfWeek? DayOfWeek,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    string? Reason,
    DateTime CreatedAt
);