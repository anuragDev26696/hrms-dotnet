using System.Text.Json;
using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Models.Responses;
using EmployeeManagement.Api.Services;
using EmployeeManagement.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

public class AuditLogService : IAuditLogService
{
    private readonly AppDbContext _context;
    private readonly IBusinessTimeService _businessTime;
    public AuditLogService(AppDbContext context, IBusinessTimeService businessTime)
    {
        _context = context;
        _businessTime = businessTime;
    }

    public async Task LogAsync(
        int userId,
        string action,
        string entityName,
        int entityId,
        object? oldValues = null,
        object? newValues = null)
    {
        var auditLog = new AuditLog
        {
            UserId = userId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            OldValues = oldValues is null
                ? null
                : JsonSerializer.Serialize(oldValues),
            NewValues = newValues is null
                ? null
                : JsonSerializer.Serialize(newValues),
            CreatedAt = _businessTime.UtcNow
        };

        _context.AuditLogs.Add(auditLog);
        await _context.SaveChangesAsync();
    }
    public async Task<ApiResponse<PagedResponseDto<AuditResponseDto>>> SearchAsync(AuditSearchDto dto)
    {
        var pageNumber = dto.PageNumber ?? 1;
        var pageSize = dto.PageSize ?? 10;
        var isInvalidPagination  = pageNumber < 1 || pageSize < 1 || pageSize > 100;
        var invalidPageMessage = pageNumber < 1 ? "Page number must be greater than or equal to 1." : "Page size must be between 1 and 100.";

        if (isInvalidPagination )
        {
            return ApiResponse<PagedResponseDto<AuditResponseDto>>.Error(invalidPageMessage);
        }

        var query = _context.AuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrEmpty(dto.EntityName))
        {
            if (dto.EntityId != null)
            {
                query = query.Where(a => a.EntityName == dto.EntityName && a.EntityId == dto.EntityId.Value);
            }
            else
            {
                query = query.Where(a => a.EntityName == dto.EntityName);
            }
        } else if (dto.EntityId != null)
        {
            query = query.Where(a => a.EntityId == dto.EntityId.Value);
        }

        if (dto.UserId.HasValue)
        {
            query = query.Where(a => a.UserId == dto.UserId.Value);
        }
    
        if (dto.Actions != null && dto.Actions.Any())
        {
            query = query.Where(a => dto.Actions.Contains(a.Action));
        }

        var totalRecords = await query.CountAsync();
        var auditLogs = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AuditResponseDto
            {
                UserId = a.UserId,
                UserName = _context.Users.Where(e => e.Id == a.UserId).Select(e => e.Name).FirstOrDefault(),
                Action = a.Action,
                EntityName = a.EntityName,
                EntityId = a.EntityId,
                OldValues = DeserializeJson(a.OldValues),
                NewValues = DeserializeJson(a.NewValues),
                CreatedAt = a.CreatedAt
            })
            .ToListAsync();

        var response = new PagedResponseDto<AuditResponseDto>
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalRecords = totalRecords,
            Items = auditLogs.ToList()
        };

        return ApiResponse<PagedResponseDto<AuditResponseDto>>.Success(response, "Audit logs retrieved successfully.");
    }

    private static object? DeserializeJson(string? rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<object>(rawJson);
        }
        catch
        {
            return null;
        }
    }
}