namespace PetCare.Api.Contracts.BusinessHours;

public record BusinessHoursResponse(
    Guid Id,
    DayOfWeek DayOfWeek,
    TimeOnly? OpeningTime,
    TimeOnly? ClosingTime,
    bool IsClosed
);