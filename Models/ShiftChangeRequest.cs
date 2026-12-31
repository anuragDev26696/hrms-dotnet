namespace EmployeeManagement.Api.Models;

public class ShiftChangeRequest
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public int RequestedShiftId { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public string Reason { get; set; } = string.Empty;
    public ShiftChangeRequestStatus Status { get; set; } = ShiftChangeRequestStatus.Pending;
    public DateTime CreatedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public int? ReviewedBy { get; set; }
    public string? ReviewRemarks { get; set; }
    public DateTime? CancelledAt { get; set; }
    public Employee Employee { get; set; } = null!;
    public Shift RequestedShift { get; set; } = null!;
}

public enum ShiftChangeRequestStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}