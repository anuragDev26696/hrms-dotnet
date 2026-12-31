using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Api.DTOs.Leave.LeaveBalance;

public class LeaveBalanceSearchDto
{
    [Range(1, int.MaxValue)]
    public int? EmployeeId { get; set; }

    [Range(1, int.MaxValue)]
    public int? LeaveTypeId { get; set; }

    [Range(1900, 2100)]
    public int? Year { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 10;
}


public class LeaveBalanceResponseDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string EmployeeEmail { get; set; } = string.Empty;
    public int LeaveTypeId { get; set; }
    public string LeaveTypeName { get; set; } = string.Empty;
    public string LeaveTypeCode { get; set; } = string.Empty;
    public int Year { get; set; }
    public decimal AllocatedDays { get; set; }
    public decimal CarriedForwardDays { get; set; }
    public decimal UsedDays { get; set; }
    public decimal PendingDays { get; set; }
    public decimal AvailableDays { get; set; }
}

public class LeaveCreditResponseDto
{
    public int Id { get; set; }
    public int LeaveBalanceId { get; set; }
    public int LeavePolicyId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal CreditedDays { get; set; }
    public DateTime CreditedAt { get; set; }
    public string? Remarks { get; set; }
}

public class LeaveMonthlyCreditDto
{
    [Range(1900, 2100)]
    public int Year { get; set; }

    [Range(1, 12)]
    public int Month { get; set; }
}

public class LeaveYearlyCreditDto
{
    [Range(1900, 2100)]
    public int Year { get; set; }
}