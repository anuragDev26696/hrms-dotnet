
using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.Models;

namespace EmployeeManagement.Api.Mappings;

public static class PermissionMapping
{
    public static PermissionResponseDto PermissionResponse(this Permission permission)
    {
        return new PermissionResponseDto
        {
            Id = permission.Id,
            Name = permission.Name,
            Action = permission.Action,
            Resource = permission.Resource,
            Description = permission.Description ?? string.Empty,
            IsBasic = permission.IsBasic,
            IsSystem = permission.IsSystem
        };
    }
}