using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.Models.Responses;

namespace EmployeeManagement.Api.Services;

public interface IPermissionService
{
    Task<ApiResponse<List<PermissionResponseDto>>> GetAllAsync();
    Task<ApiResponse<PermissionResponseDto>> CreateAsync(PermissionCreateDto dto);
    // Task<ApiResponse<PermissionResponseDto>> UpdateAsync(int id, PermissionCreateDto dto);
    Task<ApiResponse<int?>> DeleteAsync(int id);
}