using EmployeeManagement.Api.Models;

namespace EmployeeManagement.Api.DTOs.ShiftAssignment;

public class ShiftAssignmentCreateDto
{
    public int EmployeeId { get; set; }
    public int ShiftId { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public string? Remarks { get; set; }
}

public class ShiftAssignmentResponseDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public int ShiftId { get; set; }
    public string ShiftName { get; set; } = string.Empty;
    public string ShiftCode { get; set; } = string.Empty;
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool IsOvernight { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public string? Remarks { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class ShiftAssignmentHistoryResponseDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public int ShiftAssignmentId { get; set; }
    public int? PreviousShiftId { get; set; }
    public string? PreviousShiftName { get; set; }
    public string? PreviousShiftCode { get; set; }
    public int NewShiftId { get; set; }
    public string NewShiftName { get; set; } = string.Empty;
    public string NewShiftCode { get; set; } = string.Empty;
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? PreviousEffectiveTo { get; set; }
    public DateOnly? NewEffectiveTo { get; set; }
    public ShiftAssignmentChangeSource Source { get; set; }
    public int? ShiftChangeRequestId { get; set; }
    public string? Remarks { get; set; }
    public DateTime ChangedAt { get; set; }
    public int? ChangedBy { get; set; }
}