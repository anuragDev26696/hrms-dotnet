using EmployeeManagement.Api.DTOs.Leave.LeavePolicy;
using EmployeeManagement.Api.Models.Responses;

namespace EmployeeManagement.Api.Interfaces.Leave;

public interface ILeavePolicyService
{
    Task<ApiResponse<List<LeavePolicyResponseDto>>> GetAllAsync(int? year = null);
    Task<ApiResponse<LeavePolicyResponseDto>> GetByIdAsync(int id);
    Task<ApiResponse<LeavePolicyResponseDto>> CreateAsync(LeavePolicyCreateDto dto);
    Task<ApiResponse<LeavePolicyResponseDto>> UpdateAsync(int id, LeavePolicyUpdateDto dto);
    Task<ApiResponse<int?>> DeleteAsync(int id);
    Task<ApiResponse<LeavePolicyResponseDto?>> GetApplicablePolicyAsync(int leaveTypeId, int year);
}