namespace PetCare.Api.Contracts.BusinessHours;

public record BusinessHoursRequest(
    DayOfWeek DayOfWeek,
    TimeOnly? OpeningTime,
    TimeOnly? ClosingTime,
    bool IsClosed
);