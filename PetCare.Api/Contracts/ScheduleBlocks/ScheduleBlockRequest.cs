namespace PetCare.Api.Contracts.ScheduleBlocks;

public record ScheduleBlockRequest(
    bool IsRecurring,
    DateTime? StartAt,
    DateTime? EndAt,
    DayOfWeek? DayOfWeek,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    string? Reason
);