using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Api.DTOs.Department;

public class CreateDepartmentDto
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;
    public int? ParentDepartmentId { get; set; } = null;
    public bool IsActive { get; set; } = true;
}

public class DepartmentResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? ParentDepartmentId { get; set; } = null;
    public string? ParentDepartmentName { get; set; } = null;
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; } = false;
}

public class DepartmentSearchDTO: SearchRequestDto
{
    public bool? IsDeleted { get; set; } = false;
}