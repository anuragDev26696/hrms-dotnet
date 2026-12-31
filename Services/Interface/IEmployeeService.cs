using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.DTOs.Employee;
using EmployeeManagement.Api.Models.Responses;

namespace EmployeeManagement.Api.Services;

public interface IEmployeeService
{
    Task<ApiResponse<List<EmployeeResponseDto>>> GetAllAsync();
    Task<ApiResponse<EmployeeResponseDto>> GetByIdAsync(int id);
    Task<ApiResponse<EmployeeResponseDto>> CreateAsync(EmployeeCreateDto dto);
    Task<ApiResponse<EmployeeResponseDto>> UpdateAsync(int id, EmployeeUpdateDto dto);
    Task<ApiResponse<int?>> DeleteAsync(int id);
    Task<ApiResponse<PagedResponseDto<EmployeeResponseDto>>> SearchAsync(EmployeeSearchDto dto);
    Task<ApiResponse<bool?>> SetAccountStatusAsync(int employeeId, bool isActive);
    Task<ApiResponse<EmployeeResponseDto>> ResignAsync(int id,  EmployeeResignationDto dto);
    Task<ApiResponse<EmployeeResponseDto>> AssignRolesAsync(int employeeId, EmployeeRoleAssignmentDto dto);
    Task<(bool Success, List<string> Errors, int ImportedCount)> ImportAsync(IFormFile file);
    Task<byte[]> ExportEmployeesAsync();
}