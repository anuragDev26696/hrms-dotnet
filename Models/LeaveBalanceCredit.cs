namespace EmployeeManagement.Api.Models;

public class LeaveBalanceCredit
{
    public int Id { get; set; }
    public int LeaveBalanceId { get; set; }
    public int LeavePolicyId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal CreditedDays { get; set; }
    public DateTime CreditedAt { get; set; }
    public string? Remarks { get; set; }
    public LeaveBalance LeaveBalance { get; set; } = null!;
    public LeavePolicy LeavePolicy { get; set; } = null!;
}