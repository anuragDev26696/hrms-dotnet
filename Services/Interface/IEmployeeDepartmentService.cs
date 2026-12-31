using EmployeeManagement.Api.DTOs.Employee;
using EmployeeManagement.Api.Models.Responses;

namespace EmployeeManagement.Api.Services.Interfaces;

public interface IEmployeeDepartmentService
{
    Task<ApiResponse<List<EmployeeDepartmentResponseDto>>> GetByEmployeeIdAsync(int employeeId);
    Task<ApiResponse<EmployeeDepartmentResponseDto>> AddAsync(int employeeId, EmployeeDepartmentDto dto);
    Task<ApiResponse<bool>> RemoveAsync(int employeeId, int employeeDepartmentId);
    Task<ApiResponse<EmployeeDepartmentResponseDto>> SetPrimaryAsync(int employeeId, int employeeDepartmentId);
}