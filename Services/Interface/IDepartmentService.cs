using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.DTOs.Department;
using EmployeeManagement.Api.Models.Responses;

namespace EmployeeManagement.Api.Services.Interfaces;

public interface IDepartmentService
{
    Task<ApiResponse<PagedResponseDto<DepartmentResponseDto>>> GetAllAsync(DepartmentSearchDTO searchDto);

    Task<ApiResponse<DepartmentResponseDto>> GetByIdAsync(int id);

    Task<ApiResponse<DepartmentResponseDto>> CreateAsync(CreateDepartmentDto dto);

    Task<ApiResponse<DepartmentResponseDto>> UpdateAsync(int id, CreateDepartmentDto dto);

    Task<ApiResponse<int?>> DeleteAsync(int id);
    Task<ApiResponse<int?>> RestoreAsync(int id);
}