using System.ComponentModel.DataAnnotations;
using EmployeeManagement.Api.Models;

namespace EmployeeManagement.Api.DTOs.Leave.LeavePolicy;

public class LeavePolicyBaseDto
{
    [Range(typeof(decimal), "0", "365", ErrorMessage = "Annual allocation must be between 0 and 365 days.")]
    public decimal AnnualAllocation { get; set; }

    [EnumDataType(typeof(LeaveCreditFrequency))]
    public LeaveCreditFrequency CreditFrequency { get; set; }

    [EnumDataType(typeof(LeaveCreditTiming))]
    public LeaveCreditTiming CreditTiming { get; set; }

    public bool AllowCarryForward { get; set; }

    [Range(typeof(decimal), "0", "365", ErrorMessage = "Maximum carry-forward days must be between 0 and 365.")]
    public decimal MaxCarryForwardDays { get; set; }
}

public class LeavePolicyCreateDto
{
    [Range(1, int.MaxValue)]
    public int LeaveTypeId { get; set; }
    [Range(1900, 2100)]
    public int Year { get; set; }
    [Range(typeof(decimal), "0", "365", ErrorMessage = "Annual allocation must be between 0 and 365 days.")]
    public decimal AnnualAllocation { get; set; }

    [EnumDataType(typeof(LeaveCreditFrequency))]
    public LeaveCreditFrequency CreditFrequency { get; set; }

    [EnumDataType(typeof(LeaveCreditTiming))]
    public LeaveCreditTiming CreditTiming { get; set; }

    public bool AllowCarryForward { get; set; }

    [Range(typeof(decimal), "0", "365", ErrorMessage = "Maximum carry-forward days must be between 0 and 365.")]
    public decimal MaxCarryForwardDays { get; set; }
}


public class LeavePolicyUpdateDto: LeavePolicyCreateDto
{
    public bool IsActive { get; set; }
}


public class LeavePolicyResponseDto: LeavePolicyUpdateDto
{
    public int Id { get; set; }
    public string LeaveTypeName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}