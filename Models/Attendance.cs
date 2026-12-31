namespace EmployeeManagement.Api.Models;

public class Attendance
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public DateOnly AttendanceDate { get; set; }
    public AttendanceStatus Status { get; set; }
    public string? Remarks { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public int? CreatedBy { get; set; }
    public int? UpdatedBy { get; set; }
    public Employee Employee { get; set; } = null!;
    public ICollection<AttendanceSession> Sessions { get; set; } = new List<AttendanceSession>();
}


public class AttendanceSession
{
    public int Id { get; set; }
    public int AttendanceId { get; set; }
    public int SessionNumber { get; set; }
    public DateTime CheckInAt { get; set; }
    public DateTime? CheckOutAt { get; set; }
    public AttendanceSessionEndReason? EndReason { get; set; }
    public AttendanceSource Source { get; set; }
    public string? Remarks { get; set; }
    public bool IsSuperseded { get; set; }
    public DateTime? SupersededAt { get; set; }
    public int? SupersededBy { get; set; }
    public int? AttendanceRequestId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public Attendance Attendance { get; set; } = null!;
    public AttendanceRequest? AttendanceRequest { get; set; }
}

public enum AttendanceSource
{
    Employee = 1,
    Admin = 2
}
public enum AttendanceStatus
{
    Present = 1,
    Absent = 2,
    HalfDay = 3,
    OnLeave = 4,
    Holiday = 5,
    WeeklyOff = 6
}
public enum AttendanceSessionEndReason
{
    LunchBreak = 1,
    TeaBreak = 2,
    PersonalBreak = 3,
    OfficialWork = 4,
    EndOfDay = 5,
    Other = 6
}