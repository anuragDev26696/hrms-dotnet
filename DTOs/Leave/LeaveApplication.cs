using System.ComponentModel.DataAnnotations;
using EmployeeManagement.Api.DTOs.Leave.LeaveApproval;
using EmployeeManagement.Api.Models;

namespace EmployeeManagement.Api.DTOs.Leave.LeaveApplication;

public class LeaveApplicationCreateDto
{
    [Range(1, int.MaxValue)]
    public int LeaveTypeId { get; set; }

    [Required]
    public DateOnly StartDate { get; set; }

    [Required]
    public DateOnly EndDate { get; set; }
    public bool IsHalfDay { get; set; }
    public HalfDayPeriod? HalfDayPeriod { get; set; }

    [Required]
    [StringLength(1000, MinimumLength = 5)]
    public string Reason { get; set; } = string.Empty;
}


public class LeaveApplicationUpdateDto: LeaveApplicationCreateDto {}


public class LeaveApplicationSearchDto
{
    [Range(1, int.MaxValue)]
    public int? EmployeeId { get; set; }
    [Range(1, int.MaxValue)]
    public int? LeaveTypeId { get; set; }
    public LeaveApplicationStatus? Status { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 10;
}


public class LeaveApplicationResponseDto: LeaveApplicationCreateDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string EmployeeEmail { get; set; } = string.Empty;
    public string LeaveTypeName { get; set; } = string.Empty;
    public string LeaveTypeCode { get; set; } = string.Empty;
    public decimal TotalDays { get; set; }
    public LeaveApplicationStatus Status { get; set; }
    public DateTime AppliedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<LeaveApprovalHistoryDto> ApprovalHistory { get; set; } = new();
}