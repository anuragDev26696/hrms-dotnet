using EmployeeManagement.Api.DTOs.EmployeeShiftAssignment;
using EmployeeManagement.Api.DTOs.ShiftAssignment;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Models.Responses;

namespace EmployeeManagement.Api.Services.Interfaces;

public interface IShiftAssignmentService
{
    Task<ApiResponse<ShiftAssignmentResponseDto>> AssignAsync(ShiftAssignmentCreateDto dto);

    Task<ApiResponse<List<ShiftAssignmentResponseDto>>> GetHistoryAsync(int employeeId);

    Task<ApiResponse<ShiftAssignmentResponseDto>> GetCurrentAsync(int employeeId, DateOnly? date);

    Task<ApiResponse<List<ShiftAssignmentResponseDto>>> GetRosterAsync(EmployeeShiftRosterDto dto);

    Task<ApiResponse<ShiftAssignmentResponseDto>> ApplyChangeAsync(
        ShiftAssignmentCreateDto dto,
        ShiftAssignmentChangeSource source,
        int? shiftChangeRequestId = null);

    Task<ApiResponse<ShiftAssignmentResponseDto>> ApplyApprovedRequestAsync(
        int shiftChangeRequestId,
        int reviewerId,
        string? reviewRemarks);

    Task<ApiResponse<List<ShiftAssignmentHistoryResponseDto>>> GetAuditHistoryAsync(int employeeId);
}