namespace EmployeeManagement.Api.Models;
public class Employee
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public int PrimaryRoleId { get; set; }
    public string? Gender { get; set; } = null;
    public DateOnly? DateOfBirth { get; set; } = null;
    public DateOnly? JoiningDate { get; set; } = null;
    public string? EmployeeId { get; set; } = null;
    public string? Designation { get; set; } = null;
    public DateOnly? ResignationDate { get; set; } = null;
    public Role PrimaryRole { get; set; } = null!;
    public ICollection<EmployeeDepartment> EmployeeDepartments { get; set; } = new List<EmployeeDepartment>();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public int? CreatedBy { get; set;}
    public int? UpdatedBy { get; set;}
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }
}