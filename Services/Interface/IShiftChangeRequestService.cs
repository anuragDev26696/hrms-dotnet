using EmployeeManagement.Api.DTOs.ShiftChangeRequest;
using EmployeeManagement.Api.Models.Responses;

namespace EmployeeManagement.Api.Services.Interfaces;

public interface IShiftChangeRequestService
{
    Task<ApiResponse<ShiftChangeRequestResponseDto>> CreateAsync(ShiftChangeRequestCreateDto dto);

    Task<ApiResponse<List<ShiftChangeRequestResponseDto>>> GetMyRequestsAsync();

    Task<ApiResponse<List<ShiftChangeRequestResponseDto>>> SearchAsync(ShiftChangeRequestSearchDto dto);

    Task<ApiResponse<ShiftChangeRequestResponseDto>> ApproveAsync(int id, ShiftChangeRequestReviewDto dto);

    Task<ApiResponse<ShiftChangeRequestResponseDto>> RejectAsync(int id, ShiftChangeRequestReviewDto dto);

    Task<ApiResponse<ShiftChangeRequestResponseDto>> CancelAsync(int id);
}