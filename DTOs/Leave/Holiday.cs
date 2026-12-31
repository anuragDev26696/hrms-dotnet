using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Api.DTOs.Leave.Holiday;

public class HolidayCreateDto
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
    [Required]
    public DateOnly Date { get; set; }
    [StringLength(500)]
    public string? Description { get; set; }
}


public class HolidayUpdateDto: HolidayCreateDto
{
    public bool IsActive { get; set; }
}


public class HolidayResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
