using EmployeeManagement.Api.DTOs.Leave.LeaveType;
using EmployeeManagement.Api.Models.Responses;

namespace EmployeeManagement.Api.Interfaces.Leave;

public interface ILeaveTypeService
{
    Task<ApiResponse<List<LeaveTypeResponseDto>>> GetAllAsync();
    Task<ApiResponse<LeaveTypeResponseDto>> GetByIdAsync(int id);
    Task<ApiResponse<LeaveTypeResponseDto>> CreateAsync(LeaveTypeCreateDto dto);

    Task<ApiResponse<LeaveTypeResponseDto>> UpdateAsync(int id, LeaveTypeUpdateDto dto);
    Task<ApiResponse<int?>> DeleteAsync(int id);
}