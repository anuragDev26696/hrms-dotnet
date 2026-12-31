namespace EmployeeManagement.Api.Models;

public class LeaveBalance
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public int LeaveTypeId { get; set; }
    public int Year { get; set; }
    public decimal AllocatedDays { get; set; }
    public decimal CarriedForwardDays { get; set; }
    public decimal UsedDays { get; set; }
    public decimal PendingDays { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public int? UpdatedBy { get; set; }
    public Employee Employee { get; set; } = null!;
    public LeaveType LeaveType { get; set; } = null!;
    public decimal AvailableDays => AllocatedDays + CarriedForwardDays - UsedDays - PendingDays;
    public ICollection<LeaveApplicationBalanceAllocation> ApplicationAllocations { get; set; } = new List<LeaveApplicationBalanceAllocation>();
    public ICollection<LeaveBalanceCredit> Credits { get; set; } = new List<LeaveBalanceCredit>();
}

public class LeaveApplicationBalanceAllocation
{
    public int Id { get; set; }

    public int LeaveApplicationId { get; set; }
    public int EmployeeLeaveBalanceId { get; set; }

    public decimal Days { get; set; }

    public LeaveApplication LeaveApplication { get; set; } = null!;
    public LeaveBalance EmployeeLeaveBalance { get; set; } = null!;
}