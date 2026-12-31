using EmployeeManagement.Api.DTOs.Leave.Holiday;
using EmployeeManagement.Api.Models.Responses;

namespace EmployeeManagement.Api.Interfaces.Leave;

public interface IHolidayService
{
    Task<ApiResponse<List<HolidayResponseDto>>> GetByYearAsync(int year);
    Task<ApiResponse<HolidayResponseDto>> GetByIdAsync(int id);
    Task<ApiResponse<HolidayResponseDto>> CreateAsync(HolidayCreateDto dto);
    Task<ApiResponse<HolidayResponseDto>> UpdateAsync(int id, HolidayUpdateDto dto);
    Task<ApiResponse<int?>> DeleteAsync(int id);
}