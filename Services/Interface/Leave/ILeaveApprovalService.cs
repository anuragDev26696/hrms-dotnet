using EmployeeManagement.Api.DTOs.Leave.LeaveApproval;
using EmployeeManagement.Api.DTOs.Leave.LeaveApplication;
using EmployeeManagement.Api.Models.Responses;

namespace EmployeeManagement.Api.Interfaces.Leave;

public interface ILeaveApprovalService
{
    Task<ApiResponse<LeaveApplicationResponseDto>> ApproveAsync(int id, LeaveApproveDto dto);
    Task<ApiResponse<LeaveApplicationResponseDto>> RejectAsync(int id, LeaveRejectDto dto);
    Task<ApiResponse<LeaveApplicationResponseDto>> CancelAsync(int id, LeaveCancelDto dto);
}