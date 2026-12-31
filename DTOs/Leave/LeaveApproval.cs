using System.ComponentModel.DataAnnotations;
using EmployeeManagement.Api.Models;

namespace EmployeeManagement.Api.DTOs.Leave.LeaveApproval;

public class LeaveApproveDto
{
    [StringLength(500)]
    public string? Remarks { get; set; }
}

public class LeaveRejectDto
{
    [Required]
    [StringLength(500, MinimumLength = 3)]
    public string Remarks { get; set; } = string.Empty;
}

public class LeaveCancelDto
{
    [StringLength(500)]
    public string? Remarks { get; set; }
}


public class LeaveApprovalHistoryDto
{
    public int Id { get; set; }
    public int ActionBy { get; set; }
    public string ActionByName { get; set; } = string.Empty;
    public LeaveApprovalAction Action { get; set; }
    public string? Remarks { get; set; }
    public DateTime CreatedAt { get; set; }
}