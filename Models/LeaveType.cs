namespace EmployeeManagement.Api.Models;

public class LeaveType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public GenderEligibility GenderEligibility { get; set; } = GenderEligibility.All;
    public string? Description { get; set; }
    public bool IsPaid { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public int? UpdatedBy { get; set; }
    public ICollection<LeavePolicy> LeavePolicies { get; set; } = new List<LeavePolicy>();
    public ICollection<LeaveBalance> LeaveBalances { get; set; } = new List<LeaveBalance>();
    public ICollection<LeaveApplication> LeaveApplications { get; set; } = new List<LeaveApplication>();
}

public enum GenderEligibility
{
    All = 1,
    Male = 2,
    Female = 3
}