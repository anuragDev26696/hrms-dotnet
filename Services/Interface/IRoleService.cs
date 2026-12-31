using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.Models.Responses;

namespace EmployeeManagement.Api.Services;

public interface IRoleService
{
    Task<ApiResponse<List<RoleResponseDto>>> GetAllAsync();
    Task<ApiResponse<List<PermissionResponseDto>>> GetPermissionsAsync(int roleId);
    Task<ApiResponse<int?>> UpdatePermissionsAsync(int roleId, RolePermissionsUpdateDto dto);
    Task<ApiResponse<List<RoleResponseDto>>> GetRolesAsync(int userId);
    Task<ApiResponse<object?>> UpdateRolesAsync(int userId, UserRolesUpdateDto dto);
}