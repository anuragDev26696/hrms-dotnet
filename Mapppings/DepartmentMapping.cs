using EmployeeManagement.Api.DTOs.Department;
using EmployeeManagement.Api.Models;

public static class DepartmentMapping
{
    public static DepartmentResponseDto ToResponseDto(this Department department)
    {
        return new DepartmentResponseDto
        {
            Id = department.Id,
            Name = department.Name,
            ParentDepartmentId = department.ParentDepartmentId,
            ParentDepartmentName = department.ParentDepartment != null ? department.ParentDepartment?.Name : null,
            IsActive = department.IsActive,
            IsDeleted = department.IsDeleted
        };
    }
}