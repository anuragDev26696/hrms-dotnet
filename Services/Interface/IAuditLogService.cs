using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.Models.Responses;
namespace EmployeeManagement.Api.Services;

public interface IAuditLogService
{
    Task<ApiResponse<PagedResponseDto<AuditResponseDto>>> SearchAsync(AuditSearchDto dto);
    Task LogAsync(int userId, string action, string entityName, int entityId, object? oldValues = null, object? newValues = null);
}