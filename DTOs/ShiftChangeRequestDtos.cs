using EmployeeManagement.Api.Models;

namespace EmployeeManagement.Api.DTOs.ShiftChangeRequest;

public class ShiftChangeRequestCreateDto
{
    public int RequestedShiftId { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public class ShiftChangeRequestReviewDto
{
    public string? ReviewRemarks { get; set; }
}

public class ShiftChangeRequestResponseDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public int RequestedShiftId { get; set; }
    public string RequestedShiftName { get; set; } = string.Empty;
    public string RequestedShiftCode { get; set; } = string.Empty;
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool IsOvernight { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public string Reason { get; set; } = string.Empty;
    public ShiftChangeRequestStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public int? ReviewedBy { get; set; }
    public string? ReviewRemarks { get; set; }
    public DateTime? CancelledAt { get; set; }
}

public class ShiftChangeRequestSearchDto: SearchRequestDto
{
    public int? EmployeeId { get; set; }
    public int? RequestedShiftId { get; set; }
    public ShiftChangeRequestStatus? Status { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}