using System.Security.Claims;
using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.DTOs.Shift;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Models.Responses;
using EmployeeManagement.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Services;

public class ShiftService(
    AppDbContext context,
    IHttpContextAccessor httpContextAccessor
) : IShiftService
{
    private const int MaximumPageSize = 100;
    private const ShiftWorkingDay ValidWorkingDays = ShiftWorkingDay.All;

    private int? CurrentUserId => int.TryParse(httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ? userId : null;

    public async Task<ApiResponse<PagedResponseDto<ShiftResponseDto>>> SearchAsync(ShiftSearchDto dto)
    {
        int pageNumber = dto.PageNumber ?? 1;
        int pageSize = dto.PageSize ?? 10;

        if (pageNumber < 1 || pageSize < 1 || pageSize > MaximumPageSize)
        {
            return ApiResponse<PagedResponseDto<ShiftResponseDto>>.Error("Invalid pagination parameters.");
        }

        var query = context.Shifts.AsNoTracking().Where(x => !x.IsDeleted);

        if (!string.IsNullOrWhiteSpace(dto.Keyword))
        {
            var keyword = dto.Keyword.Trim();
            query = query.Where(x => x.Name.Contains(keyword) || x.Code.Contains(keyword));
        }

        if (dto.IsActive.HasValue)
        {
            query = query.Where(x => x.IsActive == dto.IsActive.Value);
        }

        query = ApplySorting(query, dto.OrderBy, dto.OrderDirection);
        var totalRecords = await query.CountAsync();
        var shifts = await query.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
        var items = shifts.Select(MapToResponse).ToList();

        var response = new PagedResponseDto<ShiftResponseDto>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalRecords = totalRecords,
            TotalPages = (int)Math.Ceiling(totalRecords / (double)pageSize)
        };

        return ApiResponse<PagedResponseDto<ShiftResponseDto>>.Success(response, "Shifts retrieved successfully.");
    }

    public async Task<ApiResponse<ShiftResponseDto>> GetByIdAsync(int id)
    {
        var shift = await context.Shifts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (shift is null)
        {
            return ApiResponse<ShiftResponseDto>.Error("Shift not found.");
        }
        return ApiResponse<ShiftResponseDto>.Success(MapToResponse(shift), "Shift retrieved successfully.");
    }

    public async Task<ApiResponse<ShiftResponseDto>> CreateAsync(ShiftCreateDto dto)
    {
        var validation = Validate(dto);
        if (validation is not null)
        {
            return ApiResponse<ShiftResponseDto>.Error(validation);
        }

        var name = dto.Name.Trim();
        var code = dto.Code.Trim().ToUpperInvariant();

        var duplicate = await context.Shifts.AnyAsync(x =>
            !x.IsDeleted &&
            (x.Name.ToLower() == name.ToLower() || x.Code == code)
            );

        if (duplicate)
        {
            return ApiResponse<ShiftResponseDto>.Error("A shift with the same name or code already exists.", statusCode: 409);
        }

        var now = DateTime.UtcNow;
        var shift = new Shift
        {
            Name = name,
            Code = code,
            Description = dto.Description?.Trim(),
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            IsOvernight = dto.IsOvernight,
            BreakDurationMinutes = dto.BreakDurationMinutes,
            GracePeriodMinutes = dto.GracePeriodMinutes,
            WorkingDays = dto.WorkingDays,
            IsActive = true,
            CreatedAt = now,
            CreatedBy = CurrentUserId
        };

        context.Shifts.Add(shift);
        await context.SaveChangesAsync();

        return ApiResponse<ShiftResponseDto>.Success(MapToResponse(shift), "Shift created successfully.", 201);
    }

    public async Task<ApiResponse<ShiftResponseDto>> UpdateAsync(int id, ShiftUpdateDto dto)
    {
        var validation = Validate(dto);
        if (validation is not null)
        {
            return ApiResponse<ShiftResponseDto>.Error(validation);
        }

        var shift = await context.Shifts.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (shift is null)
        {
            return ApiResponse<ShiftResponseDto>.Error("Shift not found.", statusCode: 404);
        }

        var name = dto.Name.Trim();
        var code = dto.Code.Trim().ToUpperInvariant();

        var duplicate = await context.Shifts.AnyAsync(x =>
            x.Id != id &&
            !x.IsDeleted &&
            (x.Name.ToLower() == name.ToLower() || x.Code == code)
            );

        if (duplicate)
        {
            return ApiResponse<ShiftResponseDto>.Error("A shift with the same name or code already exists.", statusCode: 409);
        }

        shift.Name = name;
        shift.Code = code;
        shift.Description = dto.Description?.Trim();
        shift.StartTime = dto.StartTime;
        shift.EndTime = dto.EndTime;
        shift.IsOvernight = dto.IsOvernight;
        shift.BreakDurationMinutes = dto.BreakDurationMinutes;
        shift.GracePeriodMinutes = dto.GracePeriodMinutes;
        shift.WorkingDays = dto.WorkingDays;
        shift.UpdatedAt = DateTime.UtcNow;
        shift.UpdatedBy = CurrentUserId;

        await context.SaveChangesAsync();

        return ApiResponse<ShiftResponseDto>.Success(MapToResponse(shift), "Shift updated successfully.");
    }

    public async Task<ApiResponse<ShiftResponseDto>> UpdateStatusAsync(int id, ShiftStatusUpdateDto dto)
    {
        var shift = await context.Shifts.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

        if (shift is null)
        {
            return ApiResponse<ShiftResponseDto>.Error("Shift not found.", statusCode: 404);
        }

        if (shift.IsActive == dto.IsActive)
        {
            return ApiResponse<ShiftResponseDto>.Warning("Shift already has the requested status.", MapToResponse(shift));
        }

        shift.IsActive = dto.IsActive;
        shift.UpdatedAt = DateTime.UtcNow;
        shift.UpdatedBy = CurrentUserId;

        await context.SaveChangesAsync();

        var message = dto.IsActive ? "Shift activated successfully." : "Shift deactivated successfully.";

        return ApiResponse<ShiftResponseDto>.Success(MapToResponse(shift), message);
    }

    private static string? Validate(ShiftCreateDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            return "Shift name is required.";
        }

        if (dto.Name.Trim().Length > 100)
        {
            return "Shift name cannot exceed 100 characters.";
        }

        if (string.IsNullOrWhiteSpace(dto.Code))
        {
            return "Shift code is required.";
        }

        if (dto.Code.Trim().Length > 30)
        {
            return "Shift code cannot exceed 30 characters.";
        }

        if (dto.Description?.Length > 500)
        {
            return "Description cannot exceed 500 characters.";
        }

        if (dto.StartTime == dto.EndTime)
        {
            return "Shift start time and end time cannot be the same.";
        }

        if (!dto.IsOvernight && dto.EndTime < dto.StartTime)
        {
            return "End time must be later than start time for a non-overnight shift.";
        }

        if (dto.IsOvernight && dto.EndTime > dto.StartTime)
        {
            return "End time must be earlier than start time for an overnight shift.";
        }

        if (dto.BreakDurationMinutes < 0)
        {
            return "Break duration cannot be negative.";
        }

        if (dto.GracePeriodMinutes < 0)
        {
            return "Grace period cannot be negative.";
        }

        var duration = GetDurationMinutes(
            dto.StartTime,
            dto.EndTime,
            dto.IsOvernight);

        if (dto.BreakDurationMinutes >= duration)
        {
            return "Break duration must be less than the shift duration.";
        }

        if (dto.WorkingDays == ShiftWorkingDay.None ||
            (dto.WorkingDays & ~ValidWorkingDays) != 0)
        {
            return "Select at least one valid working day.";
        }

        return null;
    }

    private static int GetDurationMinutes(TimeOnly start, TimeOnly end, bool isOvernight)
    {
        var duration = (int)(end.ToTimeSpan() - start.ToTimeSpan()).TotalMinutes;
        return isOvernight ? duration + 1440 : duration;
    }

    private static ShiftResponseDto MapToResponse(Shift shift)
    {
        var duration = GetDurationMinutes(shift.StartTime, shift.EndTime, shift.IsOvernight);
        return new ShiftResponseDto
        {
            Id = shift.Id,
            Name = shift.Name,
            Code = shift.Code,
            Description = shift.Description,
            StartTime = shift.StartTime,
            EndTime = shift.EndTime,
            IsOvernight = shift.IsOvernight,
            DurationMinutes = duration,
            BreakDurationMinutes = shift.BreakDurationMinutes,
            WorkingMinutes = duration - shift.BreakDurationMinutes,
            GracePeriodMinutes = shift.GracePeriodMinutes,
            WorkingDays = shift.WorkingDays,
            IsActive = shift.IsActive,
            CreatedAt = shift.CreatedAt,
            UpdatedAt = shift.UpdatedAt
        };
    }

    private static IQueryable<Shift> ApplySorting(IQueryable<Shift> query, string? orderBy, string? orderDirection)
    {
        var descending = string.Equals(orderDirection, "desc", StringComparison.OrdinalIgnoreCase);

        return (orderBy?.ToLowerInvariant(), descending) switch
        {
            ("name", false) => query.OrderBy(x => x.Name),
            ("name", true) => query.OrderByDescending(x => x.Name),

            ("code", false) => query.OrderBy(x => x.Code),
            ("code", true) => query.OrderByDescending(x => x.Code),

            ("starttime", false) => query.OrderBy(x => x.StartTime),
            ("starttime", true) => query.OrderByDescending(x => x.StartTime),

            ("createdat", false) => query.OrderBy(x => x.CreatedAt),
            ("createdat", true) => query.OrderByDescending(x => x.CreatedAt),

            _ => query.OrderBy(x => x.Name)
        };
    }
}