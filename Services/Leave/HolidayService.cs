using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.DTOs.Leave.Holiday;
using EmployeeManagement.Api.Interfaces.Leave;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Models.Responses;
using EmployeeManagement.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Services.Leave;

public class HolidayService(
    AppDbContext context,
    IBusinessTimeService businessTime) : IHolidayService
{
    public async Task<ApiResponse<List<HolidayResponseDto>>> GetByYearAsync(int year)
    {
        if (year < 1900 || year > 2100)
        {
            return ApiResponse<List<HolidayResponseDto>>.Error("Invalid year.", statusCode: 400);
        }

        var holidays = await context.Holidays
            .AsNoTracking()
            .Where(x => x.Date.Year == year && !x.IsDeleted)
            .OrderBy(x => x.Date)
            .Select(x => MapToResponse(x))
            .ToListAsync();

        return ApiResponse<List<HolidayResponseDto>>.Success(holidays, "Holidays retrieved successfully.");
    }

    public async Task<ApiResponse<HolidayResponseDto>> GetByIdAsync(int id)
    {
        var holiday = await context.Holidays
            .AsNoTracking()
            .Where(x => x.Id == id && !x.IsDeleted)
            .Select(x => MapToResponse(x))
            .FirstOrDefaultAsync();

        if (holiday is null)
        {
            return ApiResponse<HolidayResponseDto>.Error("Holiday not found.", statusCode: 404);
        }
        return ApiResponse<HolidayResponseDto>.Success(holiday, "Holiday retrieved successfully.");
    }

    public async Task<ApiResponse<HolidayResponseDto>> CreateAsync(HolidayCreateDto dto)
    {
        var duplicateExists = await context.Holidays.AnyAsync(x =>
            x.Date == dto.Date &&
            x.IsActive &&
            !x.IsDeleted);

        if (duplicateExists)
        {
            return ApiResponse<HolidayResponseDto>.Error("An active holiday already exists for this date.", statusCode: 409);
        }

        var holiday = new Holiday
        {
            Name = dto.Name.Trim(),
            Date = dto.Date,
            Description = dto.Description?.Trim(),
            IsActive = true,
            CreatedAt = businessTime.UtcNow
        };

        context.Holidays.Add(holiday);
        await context.SaveChangesAsync();
        var response = MapToResponse(holiday);
        return ApiResponse<HolidayResponseDto>.Success(response, "Holiday created successfully.", 201);
    }

    public async Task<ApiResponse<HolidayResponseDto>> UpdateAsync(int id, HolidayUpdateDto dto)
    {
        var holiday = await context.Holidays.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (holiday is null)
        {
            return ApiResponse<HolidayResponseDto>.Error("Holiday not found.", statusCode: 404);
        }

        var duplicateExists = await context.Holidays.AnyAsync(x =>
            x.Id != id &&
            x.Date == dto.Date &&
            x.IsActive &&
            !x.IsDeleted);

        if (duplicateExists)
        {
            return ApiResponse<HolidayResponseDto>.Error("An active holiday already exists for this date.", statusCode: 409);
        }

        holiday.Name = dto.Name.Trim();
        holiday.Date = dto.Date;
        holiday.Description = dto.Description?.Trim();
        holiday.IsActive = dto.IsActive;
        holiday.UpdatedAt = businessTime.UtcNow;

        await context.SaveChangesAsync();

        return ApiResponse<HolidayResponseDto>.Success(
            MapToResponse(holiday),
            "Holiday updated successfully.");
    }

    public async Task<ApiResponse<int?>> DeleteAsync(int id)
    {
        var holiday = await context.Holidays.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (holiday is null)
        {
            return ApiResponse<int?>.Error("Holiday not found.", 404);
        }

        holiday.IsDeleted = true;
        holiday.IsActive = false;
        holiday.UpdatedAt = businessTime.UtcNow;

        await context.SaveChangesAsync();
        return ApiResponse<int?>.Success(holiday.Id, "Holiday deleted successfully.");
    }

    private static HolidayResponseDto MapToResponse(Holiday holiday)
    {
        return new HolidayResponseDto
        {
            Id = holiday.Id,
            Name = holiday.Name,
            Date = holiday.Date,
            Description = holiday.Description,
            IsActive = holiday.IsActive,
            CreatedAt = holiday.CreatedAt,
            UpdatedAt = holiday.UpdatedAt
        };
    }
}