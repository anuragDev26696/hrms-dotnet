namespace EmployeeManagement.Api.Models;

public class AttendanceRequest
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public DateOnly AttendanceDate { get; set; }
    public string Reason { get; set; } = null!;
    public AttendanceRequestStatus Status { get; set; } = AttendanceRequestStatus.Pending;
    public DateTime AppliedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt { get; set; }
    public int? ReviewedBy { get; set; }
    public string? ReviewRemarks { get; set; }
    public Employee Employee { get; set; } = null!;
    public ICollection<AttendanceRequestSession> Sessions { get; set; } = new List<AttendanceRequestSession>();
}

public class AttendanceRequestSession
{
    public int Id { get; set; }
    public int AttendanceRequestId { get; set; }
    public int SessionNumber { get; set; }
    public DateTime CheckInAt { get; set; }
    public DateTime CheckOutAt { get; set; }
    public AttendanceSessionEndReason? EndReason { get; set; }
    public AttendanceRequest AttendanceRequest { get; set; } = null!;
}

public enum AttendanceRequestStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}