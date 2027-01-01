using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.DTOs.Leave.LeaveType;
using EmployeeManagement.Api.Interfaces.Leave;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Models.Responses;
using EmployeeManagement.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Services.Leave;

public class LeaveTypeService(AppDbContext context, IBusinessTimeService businessTime) : ILeaveTypeService
{
    public async Task<ApiResponse<List<LeaveTypeResponseDto>>> GetAllAsync()
    {
        var leaveTypes = await context.LeaveTypes
            .AsNoTracking()
            .Where(x => !x.IsDeleted)
            .OrderBy(x => x.Name)
            .Select(x => MapToResponse(x))
            .ToListAsync();

        return ApiResponse<List<LeaveTypeResponseDto>>.Success(leaveTypes, "Leave types retrieved successfully.");
    }

    public async Task<ApiResponse<LeaveTypeResponseDto>> GetByIdAsync(int id)
    {
        var leaveType = await context.LeaveTypes
            .AsNoTracking()
            .Where(x => x.Id == id && !x.IsDeleted)
            .Select(x => MapToResponse(x))
            .FirstOrDefaultAsync();

        if (leaveType is null)
        {
            return ApiResponse<LeaveTypeResponseDto>.Error("Leave type not found.", statusCode: 404);
        }

        return ApiResponse<LeaveTypeResponseDto>.Success(leaveType, "Leave type retrieved successfully.");
    }

    public async Task<ApiResponse<LeaveTypeResponseDto>> CreateAsync(LeaveTypeCreateDto dto)
    {
        var normalizedName = dto.Name.Trim();
        var normalizedCode = dto.Code.Trim();

        var duplicateExists = await context.LeaveTypes.AnyAsync(x =>
            !x.IsDeleted &&
            (x.Name.ToLower() == normalizedName.ToLower() ||
             x.Code.ToLower() == normalizedCode.ToLower()));

        if (duplicateExists)
        {
            return ApiResponse<LeaveTypeResponseDto>.Error("A leave type with the same name or code already exists.", statusCode: 409);
        }

        var leaveType = new LeaveType
        {
            Name = normalizedName,
            Code = normalizedCode,
            Description = dto.Description?.Trim(),
            IsPaid = dto.IsPaid,
            IsActive = true,
            IsDeleted = false,
            GenderEligibility = dto.GenderEligibility,
            CreatedAt = businessTime.UtcNow
        };

        context.LeaveTypes.Add(leaveType);
        await context.SaveChangesAsync();
        return ApiResponse<LeaveTypeResponseDto>.Success(MapToResponse(leaveType), "Leave type created successfully.", 201);
    }

    public async Task<ApiResponse<LeaveTypeResponseDto>> UpdateAsync(int id, LeaveTypeUpdateDto dto)
    {
        var leaveType = await context.LeaveTypes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (leaveType is null)
        {
            return ApiResponse<LeaveTypeResponseDto>.Error("Leave type not found.", statusCode: 404);
        }

        var normalizedName = dto.Name.Trim();
        var normalizedCode = dto.Code.Trim();

        var duplicateExists = await context.LeaveTypes.AnyAsync(x =>
            x.Id != id &&
            !x.IsDeleted &&
            (x.Name.ToLower() == normalizedName.ToLower() ||
             x.Code.ToLower() == normalizedCode.ToLower()));

        if (duplicateExists)
        {
            return ApiResponse<LeaveTypeResponseDto>.Error("A leave type with the same name or code already exists.", statusCode: 409);
        }

        leaveType.Name = normalizedName;
        leaveType.Code = normalizedCode;
        leaveType.Description = dto.Description?.Trim();
        leaveType.IsPaid = dto.IsPaid;
        leaveType.IsActive = dto.IsActive;
        leaveType.GenderEligibility = dto.GenderEligibility;
        leaveType.UpdatedAt = businessTime.UtcNow;

        await context.SaveChangesAsync();
        return ApiResponse<LeaveTypeResponseDto>.Success(MapToResponse(leaveType), "Leave type updated successfully.");
    }

    public async Task<ApiResponse<int?>> DeleteAsync(int id)
    {
        var leaveType = await context.LeaveTypes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (leaveType is null)
        {
            return ApiResponse<int?>.Error("Leave type not found.", statusCode: 404);
        }

        var isReferenced =
            await context.LeavePolicies.AnyAsync(x => x.LeaveTypeId == id) ||
            await context.LeaveBalance.AnyAsync(x => x.LeaveTypeId == id) ||
            await context.LeaveApplications.AnyAsync(x => x.LeaveTypeId == id);

        if (isReferenced)
        {
            return ApiResponse<int?>.Error("This leave type is already in use and cannot be deleted. Deactivate it instead.", statusCode: 409);
        }

        leaveType.IsDeleted = true;
        leaveType.IsActive = false;
        leaveType.UpdatedAt = businessTime.UtcNow;

        await context.SaveChangesAsync();
        return ApiResponse<int?>.Success(leaveType.Id, "Leave type deleted successfully.");
    }

    private static LeaveTypeResponseDto MapToResponse(LeaveType leaveType)
    {
        return new LeaveTypeResponseDto
        {
            Id = leaveType.Id,
            Name = leaveType.Name,
            Code = leaveType.Code,
            GenderEligibility = leaveType.GenderEligibility,
            Description = leaveType.Description,
            IsPaid = leaveType.IsPaid,
            IsActive = leaveType.IsActive,
            CreatedAt = leaveType.CreatedAt,
            UpdatedAt = leaveType.UpdatedAt
        };
    }
}