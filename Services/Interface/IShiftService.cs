using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.DTOs.Shift;
using EmployeeManagement.Api.Models.Responses;

namespace EmployeeManagement.Api.Services.Interfaces;

public interface IShiftService
{
    Task<ApiResponse<PagedResponseDto<ShiftResponseDto>>> SearchAsync(ShiftSearchDto dto);

    Task<ApiResponse<ShiftResponseDto>> GetByIdAsync(int id);

    Task<ApiResponse<ShiftResponseDto>> CreateAsync(ShiftCreateDto dto);

    Task<ApiResponse<ShiftResponseDto>> UpdateAsync(int id, ShiftUpdateDto dto);

    Task<ApiResponse<ShiftResponseDto>> UpdateStatusAsync(int id, ShiftStatusUpdateDto dto);
}