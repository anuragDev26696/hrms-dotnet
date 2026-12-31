using EmployeeManagement.Api.Models;

namespace EmployeeManagement.Api.DTOs.Shift;

public class ShiftCreateDto
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool IsOvernight { get; set; }
    public int BreakDurationMinutes { get; set; }
    public int GracePeriodMinutes { get; set; }
    public ShiftWorkingDay WorkingDays { get; set; }
}

public class ShiftUpdateDto : ShiftCreateDto
{
}

public class ShiftResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool IsOvernight { get; set; }
    public int DurationMinutes { get; set; }
    public int BreakDurationMinutes { get; set; }
    public int WorkingMinutes { get; set; }
    public int GracePeriodMinutes { get; set; }
    public ShiftWorkingDay WorkingDays { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class ShiftStatusUpdateDto
{
    public bool IsActive { get; set; }
}


public class ShiftSearchDto: SearchRequestDto
{
}