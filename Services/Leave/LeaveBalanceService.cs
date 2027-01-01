using System.Security.Claims;
using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.DTOs.Leave.LeaveBalance;
using EmployeeManagement.Api.Interfaces.Leave;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Models.Responses;
using EmployeeManagement.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

public class LeaveBalanceService(AppDbContext context, IHttpContextAccessor httpContextAccessor, IBusinessTimeService businessTime) : ILeaveBalanceService
{
    public async Task<ApiResponse<PagedResponseDto<LeaveBalanceResponseDto>>> SearchAsync(LeaveBalanceSearchDto dto)
    {
        if (dto.Page < 1 || dto.PageSize < 1 || dto.PageSize > 100)
            return ApiResponse<PagedResponseDto<LeaveBalanceResponseDto>>.Error("Page must be at least 1 and page size must be between 1 and 100.");

        if (dto.Year.HasValue && (dto.Year < 1900 || dto.Year > 2100))
            return ApiResponse<PagedResponseDto<LeaveBalanceResponseDto>>.Error("Invalid year.");

        var userId = GetCurrentUserId();
        if (userId is null)
            return ApiResponse<PagedResponseDto<LeaveBalanceResponseDto>>.Error("Authenticated user not found.", statusCode: 401);

        var canViewAll = HasPermission(Permissions.LeaveViewAll);
        int? currentEmployeeId = null;

        if (!canViewAll)
        {
            currentEmployeeId = await context.Employees.AsNoTracking().Where(x => x.UserId == userId.Value && x.IsActive && !x.IsDeleted).Select(x => (int?)x.Id).FirstOrDefaultAsync();

            if (currentEmployeeId is null)
                return ApiResponse<PagedResponseDto<LeaveBalanceResponseDto>>.Error("Employee profile not found.");
        }

        var query = context.LeaveBalance.AsNoTracking().AsQueryable();
        if (!canViewAll)
        {
            query = query.Where(x => x.EmployeeId == currentEmployeeId);
        }
        else if (dto.EmployeeId.HasValue)
        {
            query = query.Where(x => x.EmployeeId == dto.EmployeeId.Value);
        }

        if (dto.LeaveTypeId.HasValue)
        {
            query = query.Where(x => x.LeaveTypeId == dto.LeaveTypeId.Value);
        }

        if (dto.Year.HasValue)
        {
            query = query.Where(x => x.Year == dto.Year.Value);
        }

        var totalRecords = await query.CountAsync();

        var balances = await query
            .Include(b => b.Employee)
            .Include(b => b.LeaveType)
            .OrderBy(x => x.Employee.Name)
            .ThenBy(x => x.LeaveType.Name)
            .ThenByDescending(x => x.Year)
            .Skip((dto.Page - 1) * dto.PageSize)
            .Take(dto.PageSize)
            .ToListAsync();

        var items = balances.Select(MapToResponse).ToList();

        var response = new PagedResponseDto<LeaveBalanceResponseDto>
        {
            Items = items,
            PageNumber = dto.Page,
            PageSize = dto.PageSize,
            TotalRecords = totalRecords,
            TotalPages = (int)Math.Ceiling(totalRecords / (double)dto.PageSize)
        };

        return ApiResponse<PagedResponseDto<LeaveBalanceResponseDto>>.Success(response, "Leave balances retrieved successfully.");
    }

    public async Task<ApiResponse<int?>> GenerateAnnualBalancesAsync(int year)
    {
        if (year < 1900 || year > 2100)
        {
            return ApiResponse<int?>.Error("Invalid year.");
        }

        if (!HasPermission(Permissions.LeaveBalanceManage))
        {
            return ApiResponse<int?>.Error("You are not authorized to generate leave balances.");
        }

        var leaveTypeIds = await context.LeaveTypes
            .AsNoTracking()
            .Where(x => x.IsActive && !x.IsDeleted && x.IsPaid)
            .Select(x => x.Id)
            .ToListAsync();

        if (leaveTypeIds.Count == 0)
        {
            return ApiResponse<int?>.Error("No active paid leave types found.");
        }

        var policies = new List<LeavePolicy>();

        foreach (var leaveTypeId in leaveTypeIds)
        {
            var policy = await context.LeavePolicies
                .AsNoTracking()
                .Include(x => x.LeaveType)
                .Where(x =>
                    x.LeaveTypeId == leaveTypeId &&
                    x.IsActive &&
                    x.Year <= year)
                .OrderByDescending(x => x.Year)
                .FirstOrDefaultAsync();

            if (policy != null)
            {
                policies.Add(policy);
            }
        }

        if (policies.Count == 0)
        {
            return ApiResponse<int?>.Error("No active paid leave policies found for the selected year.");
        }

        var policyLeaveTypeIds = policies.Select(x => x.LeaveTypeId).ToHashSet();
        var employees = await context.Employees
            .AsNoTracking()
            .Where(x => x.IsActive && !x.IsDeleted)
            .Select(x => new
            {
                x.Id,
                x.Gender
            })
            .ToListAsync();

        if (employees.Count == 0)
        {
            return ApiResponse<int?>.Success(0, "No active employees found.");
        }

        var existingBalances = await context.LeaveBalance
            .AsNoTracking()
            .Where(x => x.Year == year && policyLeaveTypeIds.Contains(x.LeaveTypeId))
            .Select(x => new
            {
                x.EmployeeId,
                x.LeaveTypeId
            })
            .ToListAsync();

        var existingKeys = existingBalances.Select(x => (x.EmployeeId, x.LeaveTypeId)).ToHashSet();

        var previousBalances = await context.LeaveBalance
            .AsNoTracking()
            .Where(x =>x.Year == year - 1 && policyLeaveTypeIds.Contains(x.LeaveTypeId))
            .ToListAsync();

        var previousBalanceLookup = previousBalances.ToDictionary(x => (x.EmployeeId, x.LeaveTypeId));

        var now = businessTime.UtcNow;
        var newBalances = new List<LeaveBalance>();

        foreach (var employee in employees)
        {
            foreach (var policy in policies)
            {
                var key = (employee.Id, policy.LeaveTypeId);
                if (existingKeys.Contains(key))
                {
                    continue;
                }

                var isEligible = policy.LeaveType.GenderEligibility switch
                {
                    GenderEligibility.All => true,
                    GenderEligibility.Male => string.Equals(employee.Gender, "Male", StringComparison.OrdinalIgnoreCase),
                    GenderEligibility.Female => string.Equals(employee.Gender, "Female", StringComparison.OrdinalIgnoreCase),

                    _ => false
                };

                if (!isEligible)
                {
                    continue;
                }

                decimal carriedForwardDays = 0;
                if (
                    policy.AllowCarryForward &&
                    policy.MaxCarryForwardDays > 0 &&
                    previousBalanceLookup.TryGetValue(key, out var previousBalance))
                {
                    var unusedDays = previousBalance.AllocatedDays + previousBalance.CarriedForwardDays - previousBalance.UsedDays - previousBalance.PendingDays;
                    carriedForwardDays = Math.Min(Math.Max(0, unusedDays), policy.MaxCarryForwardDays);
                }

                newBalances.Add(new LeaveBalance
                {
                    EmployeeId = employee.Id,
                    LeaveTypeId = policy.LeaveTypeId,
                    Year = year,
                    AllocatedDays = 0,
                    CarriedForwardDays = carriedForwardDays,
                    UsedDays = 0,
                    PendingDays = 0,
                    CreatedAt = now
                });
            }
        }

        if (newBalances.Count == 0)
        {
            return ApiResponse<int?>.Success(0, "Annual balances have already been generated or no eligible employees were found.");
        }

        await using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            context.LeaveBalance.AddRange(newBalances);
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        return ApiResponse<int?>.Success(newBalances.Count, "Annual leave balances generated successfully.");
    }
    private int? GetCurrentUserId()
    {
        var userId = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userId, out var id) ? id : null;
    }

    private bool HasPermission(string permission)
    {
        return httpContextAccessor.HttpContext?.User.HasClaim("permission", permission) ?? false;
    }


    private static LeaveBalanceResponseDto MapToResponse(LeaveBalance balance)
    {
        return new LeaveBalanceResponseDto
        {
            Id = balance.Id,
            EmployeeId = balance.EmployeeId,
            EmployeeName = balance.Employee.Name,
            EmployeeEmail = balance.Employee.Email,
            LeaveTypeId = balance.LeaveTypeId,
            LeaveTypeName = balance.LeaveType.Name,
            LeaveTypeCode = balance.LeaveType.Code,
            Year = balance.Year,
            AllocatedDays = balance.AllocatedDays,
            CarriedForwardDays = balance.CarriedForwardDays,
            UsedDays = balance.UsedDays,
            PendingDays = balance.PendingDays,
            AvailableDays = balance.AvailableDays
        };
    }
}
