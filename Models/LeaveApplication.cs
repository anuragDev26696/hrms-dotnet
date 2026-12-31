namespace EmployeeManagement.Api.Models;

public class LeaveApplication
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public int LeaveTypeId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal TotalDays { get; set; }
    public bool IsHalfDay { get; set; }
    public HalfDayPeriod? HalfDayPeriod { get; set; }
    public string Reason { get; set; } = string.Empty;
    public LeaveApplicationStatus Status { get; set; } = LeaveApplicationStatus.Pending;
    public DateTime AppliedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public int? UpdatedBy { get; set; }
    public Employee Employee { get; set; } = null!;
    public LeaveType LeaveType { get; set; } = null!;
    public ICollection<LeaveApprovalHistory> ApprovalHistory { get; set; } = new List<LeaveApprovalHistory>();
    public ICollection<LeaveApplicationBalanceAllocation> BalanceAllocations { get; set; } = new List<LeaveApplicationBalanceAllocation>();
}
public enum HalfDayPeriod
{
    FirstHalf = 1,
    SecondHalf = 2
}

public enum LeaveApplicationStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}

public class LeaveApprovalHistory
{
    public int Id { get; set; }
    public int LeaveApplicationId { get; set; }
    public int ActionBy { get; set; }
    public LeaveApprovalAction Action { get; set; }
    public string? Remarks { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public LeaveApplication LeaveApplication { get; set; } = null!;
    public User ActionByUser { get; set; } = null!;
}

public enum LeaveApprovalAction
{
    Submitted = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}