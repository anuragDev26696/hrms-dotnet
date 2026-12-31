
using EmployeeManagement.Api.DTOs.Employee;
using EmployeeManagement.Api.Models;

namespace EmployeeManagement.Api.Mappings;

public static class UserMapping
{
    public static UserResponseDto LoginUserResponse(this User user)
    {
        return new UserResponseDto
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email,
            PrimaryRoleId = user.PrimaryRoleId,
            PrimaryRoleName = user.PrimaryRole?.Name ?? string.Empty,
            IsActive = user.IsActive,

            Roles = user.UserRoles.Select(ur => new EmployeeRoleResponseDto
            {
                Id = ur.RoleId,
                Name = ur.Role.Name,
                IsPrimary = ur.RoleId == user.PrimaryRoleId
            }).ToList(),

            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            UpdatedBy = user.UpdatedBy
        };
    }
}