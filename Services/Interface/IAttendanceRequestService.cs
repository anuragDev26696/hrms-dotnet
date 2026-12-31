using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.DTOs.Attendance;
using EmployeeManagement.Api.Models.Responses;

namespace EmployeeManagement.Api.Services.Interfaces;

public interface IAttendanceRequestService
{
    Task<ApiResponse<AttendanceRequestResponseDto>> CreateAsync(int userId, AttendanceRequestCreateDto dto);

    Task<ApiResponse<AttendanceRequestResponseDto>> GetByIdAsync(
        int id,
        int userId,
        bool canViewAll);

    Task<ApiResponse<PagedResponseDto<AttendanceRequestResponseDto>>> SearchAsync(
        AttendanceRequestSearchDto dto,
        int userId,
        bool canViewAll);

    Task<ApiResponse<AttendanceRequestResponseDto>> ApproveAsync(
        int id,
        int userId,
        AttendanceRequestApproveDto dto);

    Task<ApiResponse<AttendanceRequestResponseDto>> RejectAsync(
        int id,
        int userId,
        AttendanceRequestRejectDto dto);
}
