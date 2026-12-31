using EmployeeManagement.Api.DTOs.Employee;

public class UserResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int PrimaryRoleId { get; set; }
    public string PrimaryRoleName { get; set; } = string.Empty;
    public List<EmployeeRoleResponseDto> Roles { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int UpdatedBy { get; set; }
    public bool IsActive { get; set; } = true;
}