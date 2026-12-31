using System.ComponentModel.DataAnnotations;
using EmployeeManagement.Api.Validators;
namespace EmployeeManagement.Api.DTOs.Employee;

public class EmployeeCreateDto
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
    [Required]
    [StringLength(150)]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
    [Required]
    [Phone]
    [StringLength(20)]
    public string Mobile { get; set; } = string.Empty;
    [Range(1, int.MaxValue, ErrorMessage = "Primary role is required.")]
    public int PrimaryRoleId { get; set; }
    public List<int>? RoleIds { get; set; }
    [StringLength(50, ErrorMessage = "Designation length should be 2 - 50", MinimumLength = 2)]
    public string? Designation { get; set; } = null;
    [Required]
    [MinLength(1, ErrorMessage = "At least one department is required.")]
    public List<EmployeeDepartmentDto> Departments { get; set; } = new();
    [RegularExpression("^(Male|Female|Other)$", ErrorMessage = "Gender must be Male, Female, or Other.")]
    [StringLength(20)]
    public string? Gender { get; set; } = null;
    [CustomValidation(typeof(EmployeeValidation), nameof(EmployeeValidation.ValidateDateOfBirth))]
    public DateOnly? DateOfBirth { get; set; } = null;
    [CustomValidation(typeof(EmployeeValidation), nameof(EmployeeValidation.ValidateJoiningDate))]
    public DateOnly? JoiningDate { get; set; } = null;
    [StringLength(30, MinimumLength = 2)]
    [RegularExpression("^[a-zA-Z0-9-]+$", ErrorMessage = "Employee ID can contain only letters, numbers, and hyphens.")]
    public string? EmployeeId { get; set; } = null;
    [CustomValidation(typeof(EmployeeValidation), nameof(EmployeeValidation.ValidateResignationDate))]
    public DateOnly? ResignationDate { get; set; } = null;
    public bool? IsActive { get; set; } = true;
}



public class EmployeeUpdateDto
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [Phone]
    [StringLength(10)]
    public string Mobile { get; set; } = string.Empty;
    [StringLength(50, ErrorMessage = "Designation length should be 2 - 50", MinimumLength = 2)]
    public string? Designation { get; set; } = null;
    [Required]
    [MinLength(1, ErrorMessage = "At least one department is required.")]
    public List<EmployeeDepartmentDto> Departments { get; set; } = new();
    [RegularExpression("^(Male|Female|Other)$", ErrorMessage = "Gender must be Male, Female, or Other.")]
    [StringLength(20)]
    public string? Gender { get; set; } = null;
    [CustomValidation(typeof(EmployeeValidation), nameof(EmployeeValidation.ValidateDateOfBirth))]
    public DateOnly? DateOfBirth { get; set; } = null;
    [CustomValidation(typeof(EmployeeValidation), nameof(EmployeeValidation.ValidateJoiningDate))]
    public DateOnly? JoiningDate { get; set; } = null;
    [StringLength(30, MinimumLength = 2)]
    [RegularExpression("^[a-zA-Z0-9-]+$", ErrorMessage = "Employee ID can contain only letters, numbers, and hyphens.")]
    public string? EmployeeId { get; set; } = null;
    [CustomValidation(typeof(EmployeeValidation), nameof(EmployeeValidation.ValidateResignationDate))]
    public DateOnly? ResignationDate { get; set; } = null;
    public bool IsActive { get; set; } = true;
}


public class EmployeeResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public int PrimaryRoleId { get; set; }
    public string PrimaryRoleName { get; set; } = string.Empty;
    public List<EmployeeRoleResponseDto> Roles { get; set; } = new();
    public List<EmployeeDepartmentResponseDto> Departments { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? Gender { get; set; } = null;
    public DateOnly? DateOfBirth { get; set; } = null;
    public DateOnly? JoiningDate { get; set; } = null;
    public string? EmployeeId { get; set; } = null;
    public string? Designation { get; set; } = null;
    public DateOnly? ResignationDate { get; set; } = null;
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
}

public class EmployeeDepartmentDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int DepartmentId { get; set; }
    [Range(1, int.MaxValue)]
    public int? SubDepartmentId { get; set; }
    public bool IsPrimary { get; set; }
}

public class EmployeeDepartmentResponseDto: EmployeeDepartmentDto
{
    public int Id { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string? SubDepartmentName { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class EmployeeRoleResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
}
public class EmployeeSearchDto : SearchRequestDto
{
    public List<int>? RoleIds { get; set; }
    public List<int>? DepartmentIds { get; set; }
    public string? Gender { get; set; }
    public string? EmployeeId { get; set; } = null;
    public bool? IsDeleted { get; set; } = false;
}

public class EmployeeSearchItemDto
{
    public EmployeeResponseDto Employee { get; set; } = null!;
    public int UserId { get; set; }
    public int PrimaryRoleId { get; set; }
}

public class EmployeeStatusChangeDto
{
    public bool IsActive { get; set; }
}

public class EmployeeResignationDto
{
    [Required]
    public DateOnly ResignationDate { get; set; }
}

public class EmployeeRoleAssignmentDto
{
    [Required]
    [MinLength(1)]
    public List<int> RoleIds { get; set; } = new();

    [Required]
    [Range(1, int.MaxValue)]
    public int PrimaryRoleId { get; set; }
}

public class EmployeeImportRowDto
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
    [Required]
    [StringLength(150)]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
    [Required]
    [Phone]
    [StringLength(20, MinimumLength = 10)]
    public string Mobile { get; set; } = string.Empty;
    [Required]
    [StringLength(100)]
    public string PrimaryRole { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
    [Required]
    [StringLength(150)]
    public string Department { get; set; } = string.Empty;
    [StringLength(150)]
    public string? SubDepartment { get; set; }
    [RegularExpression("^(Male|Female|Other)$")]
    [StringLength(20)]
    public string? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public DateOnly? JoiningDate { get; set; }
    [StringLength(30, MinimumLength = 2)]
    [RegularExpression("^[a-zA-Z0-9-]+$", ErrorMessage = "Employee ID can contain only letters, numbers, and hyphens.")]
    public string? EmployeeId { get; set; }
    public DateOnly? ResignationDate { get; set; }
    public bool IsActive { get; set; } = true;
}


public class ResolvedEmployeeImportRow
{
    public int RowNumber { get; set; }
    public EmployeeImportRowDto Employee { get; set; } = new();
    public int PrimaryRoleId { get; set; }
    public List<int> RoleIds { get; set; } = new();
    public int DepartmentId { get; set; }
    public int? SubDepartmentId { get; set; }
}


public class EmployeeExportDto
{
    public string? EmployeeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string PrimaryRole { get; set; } = string.Empty;
    public string? Gender { get; set; }
    public string? Designation { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public DateOnly? JoiningDate { get; set; }
    public DateOnly? ResignationDate { get; set; }
    public bool IsActive { get; set; }
    public string Department { get; set; } = string.Empty;
    public string? SubDepartment { get; set; }
}
