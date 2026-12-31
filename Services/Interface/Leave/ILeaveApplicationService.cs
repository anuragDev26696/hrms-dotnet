using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.DTOs.Leave.LeaveApplication;
using EmployeeManagement.Api.Models.Responses;

namespace EmployeeManagement.Api.Interfaces.Leave;

public interface ILeaveApplicationService
{
    Task<ApiResponse<LeaveApplicationResponseDto>> CreateAsync(LeaveApplicationCreateDto dto);
    Task<ApiResponse<LeaveApplicationResponseDto>> UpdateAsync(int id, LeaveApplicationUpdateDto dto);
    Task<ApiResponse<LeaveApplicationResponseDto>> GetByIdAsync(int id);
    Task<ApiResponse<PagedResponseDto<LeaveApplicationResponseDto>>> SearchAsync(LeaveApplicationSearchDto dto);
}