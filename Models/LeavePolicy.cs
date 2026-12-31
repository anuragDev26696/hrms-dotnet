namespace EmployeeManagement.Api.Models;

public class LeavePolicy
{
    public int Id { get; set; }
    public int LeaveTypeId { get; set; }
    public int Year { get; set; }
    public decimal AnnualAllocation { get; set; }
    public LeaveCreditFrequency CreditFrequency { get; set; }
    public LeaveCreditTiming CreditTiming { get; set; }
    public bool AllowCarryForward { get; set; }
    public decimal MaxCarryForwardDays { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int? UpdatedBy { get; set; }
    public LeaveType LeaveType { get; set; } = null!;
}
public enum LeaveCreditFrequency
{
    Yearly = 1,
    Monthly = 2
}

public enum LeaveCreditTiming
{
    BeginningOfPeriod = 1,
    EndOfPeriod = 2
}