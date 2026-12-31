using System.Linq.Expressions;
using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.DTOs.Employee;
using EmployeeManagement.Api.Models;

public static class EmployeeMapping
{
    // public static EmployeeResponseDto ToResponseDto(this Employee employee)
    // {
    //     return new EmployeeResponseDto
    //     {
    //         Id = employee.Id,
    //         Name = employee.Name,
    //         Email = employee.Email,
    //         Mobile = employee.Mobile,
    //         PrimaryRoleId = employee.PrimaryRoleId,
    //         PrimaryRoleName = employee.PrimaryRole.Name,
    //         CreatedAt = employee.CreatedAt,
    //         UpdatedAt = employee.UpdatedAt
    //     };
    // }

    public static Expression<Func<Employee, EmployeeResponseDto>> ToResponseDto()
    {
        return e => new EmployeeResponseDto
        {
            Id = e.Id,
            Name = e.Name,
            Email = e.Email,
            Mobile = e.Mobile,
            PrimaryRoleId = e.PrimaryRoleId,
            PrimaryRoleName = e.PrimaryRole.Name,
            IsActive = e.IsActive,
            IsDeleted = e.IsDeleted,
            Designation = e.Designation,
            Departments = e.EmployeeDepartments.Select(ed => new EmployeeDepartmentResponseDto
            {
                Id = ed.Id,
                DepartmentId = ed.DepartmentId,
                DepartmentName = ed.Department.Name,
                SubDepartmentId = ed.SubDepartmentId,
                SubDepartmentName = ed.SubDepartment != null ? ed.SubDepartment.Name : null,
                IsPrimary = ed.IsPrimary,
                CreatedAt = ed.CreatedAt,
            }).ToList(),
            CreatedAt = e.CreatedAt,
            UpdatedAt = e.UpdatedAt
        };
    }

    public static Expression<Func<Employee, EmployeeSearchItemDto>> ToSearchItemDto()
    {
        return e => new EmployeeSearchItemDto
        {
            Employee = new EmployeeResponseDto
            {
                Id = e.Id,
                Name = e.Name,
                Email = e.Email,
                Mobile = e.Mobile,
                PrimaryRoleId = e.PrimaryRoleId,
                PrimaryRoleName = e.PrimaryRole.Name,
                Gender = e.Gender,
                DateOfBirth = e.DateOfBirth,
                JoiningDate = e.JoiningDate,
                EmployeeId = e.EmployeeId,
                ResignationDate = e.ResignationDate,
                IsActive = e.IsActive,
                IsDeleted = e.IsDeleted,
                Designation = e.Designation,

                Departments = e.EmployeeDepartments.Select(ed => new EmployeeDepartmentResponseDto
                    {
                        Id = ed.Id,
                        DepartmentId = ed.DepartmentId,
                        DepartmentName = ed.Department.Name,
                        SubDepartmentId = ed.SubDepartmentId,
                        SubDepartmentName = ed.SubDepartment != null
                            ? ed.SubDepartment.Name
                            : null,
                        IsPrimary = ed.IsPrimary,
                        CreatedAt = ed.CreatedAt
                    })
                    .ToList(),

                CreatedAt = e.CreatedAt,
                UpdatedAt = e.UpdatedAt
            },

            UserId = e.UserId,
            PrimaryRoleId = e.PrimaryRoleId
        };
    }
}

