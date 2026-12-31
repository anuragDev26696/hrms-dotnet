using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.DTOs.Leave.LeaveBalance;
using EmployeeManagement.Api.Models.Responses;

namespace EmployeeManagement.Api.Interfaces.Leave;

public interface ILeaveBalanceService
{
    Task<ApiResponse<PagedResponseDto<LeaveBalanceResponseDto>>> SearchAsync(LeaveBalanceSearchDto dto);
    Task<ApiResponse<int?>> GenerateAnnualBalancesAsync(int year);
}