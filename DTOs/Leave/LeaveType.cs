using System.ComponentModel.DataAnnotations;
using EmployeeManagement.Api.Models;

namespace EmployeeManagement.Api.DTOs.Leave.LeaveType;

public class LeaveTypeCreateDto
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(20, MinimumLength = 2)]
    [RegularExpression("^[a-zA-Z0-9_-]+$", ErrorMessage = "Code can contain only letters, numbers, hyphens, and underscores.")]
    public string Code { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }
    public bool IsPaid { get; set; } = true;
    public GenderEligibility GenderEligibility { get; set; } = GenderEligibility.All;
}


public class LeaveTypeUpdateDto: LeaveTypeCreateDto
{
    public bool IsActive { get; set; }
}


public class LeaveTypeResponseDto: LeaveTypeUpdateDto
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}