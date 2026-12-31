namespace EmployeeManagement.Api.Models;

[Flags]
public enum ShiftWorkingDay
{
    None = 0,
    Monday = 1,
    Tuesday = 2,
    Wednesday = 4,
    Thursday = 8,
    Friday = 16,
    Saturday = 32,
    Sunday = 64,

    Weekdays = Monday | Tuesday | Wednesday | Thursday | Friday,
    Weekends = Saturday | Sunday,
    All = Monday | Tuesday | Wednesday | Thursday | Friday | Saturday | Sunday
}


public class Shift
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }

    // Shift start and end are local wall-clock times.
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }

    // Whether this shift continues into the next calendar day.
    public bool IsOvernight { get; set; }
    public int BreakDurationMinutes { get; set; }
    public int GracePeriodMinutes { get; set; }
    public ShiftWorkingDay WorkingDays { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
    public int? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int? UpdatedBy { get; set; }
}