using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.DTOs.Attendance;
using EmployeeManagement.Api.Models.Responses;

namespace EmployeeManagement.Api.Services.Interfaces;

public interface IAttendanceService
{
    Task<ApiResponse<AttendanceResponseDto>> CheckInAsync(int userId, AttendanceCheckInDto dto);

    Task<ApiResponse<AttendanceResponseDto>> CheckOutAsync(int userId, AttendanceCheckOutDto dto);

    Task<ApiResponse<AttendanceResponseDto>> GetTodayAsync(int userId);

    Task<ApiResponse<PagedResponseDto<AttendanceResponseDto>>> SearchAsync(
        AttendanceSearchDto dto,
        int userId,
        bool canViewAll);

    Task<ApiResponse<AttendanceResponseDto>> MarkAttendanceAsync(AttendanceManualMarkDto dto, int userId);
}
