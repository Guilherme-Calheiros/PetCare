namespace PetCare.Api.Models;

public class ScheduleBlock
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime? StartAt { get; set; }
    public DateTime? EndAt { get; set; }
    public DayOfWeek? DayOfWeek { get; set; }
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }
    public bool IsRecurring { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}