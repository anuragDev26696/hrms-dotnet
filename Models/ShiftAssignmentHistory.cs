namespace EmployeeManagement.Api.Models;

public class ShiftAssignmentHistory
{
    public int Id { get; set; }
    public int ShiftAssignmentId { get; set; }
    public int EmployeeId { get; set; }
    public int? PreviousShiftId { get; set; }
    public int NewShiftId { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? PreviousEffectiveTo { get; set; }
    public DateOnly? NewEffectiveTo { get; set; }
    public ShiftAssignmentChangeSource Source { get; set; }
    public int? ShiftChangeRequestId { get; set; }
    public string? Remarks { get; set; }
    public DateTime ChangedAt { get; set; }
    public int? ChangedBy { get; set; }
    public Employee Employee { get; set; } = null!;
    public ShiftAssignment ShiftAssignment { get; set; } = null!;
    public Shift? PreviousShift { get; set; }
    public Shift NewShift { get; set; } = null!;
    public ShiftChangeRequest? ShiftChangeRequest { get; set; }
}

public enum ShiftAssignmentChangeSource
{
    Admin = 1,
    ApprovedRequest = 2
}