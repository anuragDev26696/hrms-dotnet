using System.Data;
using System.Security.Claims;
using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.DTOs.Leave.LeaveApplication;
using EmployeeManagement.Api.DTOs.Leave.LeaveApproval;
using EmployeeManagement.Api.Interfaces.Leave;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Models.Responses;
using EmployeeManagement.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Services.Leave;

public class LeaveApplicationService(AppDbContext context, IWorkingDayCalculator workingDayCalculator, IHttpContextAccessor httpContextAccessor, IBusinessTimeService businessTime) : ILeaveApplicationService
{
    private int? GetCurrentUserId()
    {
        var userId = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userId, out var id) ? id : null;
    }

    private bool HasPermission(string permission)
    {
        return httpContextAccessor.HttpContext?.User.HasClaim("permission", permission) ?? false;
    }

    public async Task<ApiResponse<LeaveApplicationResponseDto>> CreateAsync(LeaveApplicationCreateDto dto)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return ApiResponse<LeaveApplicationResponseDto>.Error("Authenticated user not found.", statusCode: 401);

        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var employee = await context.Employees.FirstOrDefaultAsync(x => x.UserId == userId && x.IsActive && !x.IsDeleted);
            if (employee is null)
                return ApiResponse<LeaveApplicationResponseDto>.Error("Active employee not found.", statusCode: 404);

            var leaveType = await context.LeaveTypes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == dto.LeaveTypeId && x.IsActive && !x.IsDeleted);
            if (leaveType is null)
                return ApiResponse<LeaveApplicationResponseDto>.Error("Active leave type not found.", statusCode: 404);

            var validationError = ValidateDates(dto.StartDate, dto.EndDate, dto.IsHalfDay, dto.HalfDayPeriod);
            if (validationError is not null)
                return ApiResponse<LeaveApplicationResponseDto>.Error(validationError, statusCode: 400);

            var overlapExists = await context.LeaveApplications.AnyAsync(x =>
                x.EmployeeId == employee.Id &&
                x.Status != LeaveApplicationStatus.Rejected &&
                x.Status != LeaveApplicationStatus.Cancelled &&
                x.StartDate <= dto.EndDate &&
                x.EndDate >= dto.StartDate);

            if (overlapExists)
                return ApiResponse<LeaveApplicationResponseDto>.Error("You already have a pending or approved leave application overlapping these dates.", statusCode: 409);

            var allocations = await CalculateAllocationsAsync(employee.Id, leaveType, dto.StartDate, dto.EndDate, dto.IsHalfDay);
            if (allocations.Error != null)
                return ApiResponse<LeaveApplicationResponseDto>.Error(allocations.Error, statusCode: 400);

            var now = businessTime.UtcNow;
            var application = new LeaveApplication
            {
                EmployeeId = employee.Id,
                LeaveTypeId = leaveType.Id,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                TotalDays = allocations.TotalDays,
                IsHalfDay = dto.IsHalfDay,
                HalfDayPeriod = dto.IsHalfDay  ? dto.HalfDayPeriod : null,
                Reason = dto.Reason.Trim(),
                Status = LeaveApplicationStatus.Pending,
                AppliedAt = now
            };

            if(leaveType.IsPaid)
            {
                foreach (var allocation in allocations.Items)
                {
                    allocation.Balance.PendingDays += allocation.Days;
                    allocation.Balance.UpdatedAt = now;
                    application.BalanceAllocations.Add(new LeaveApplicationBalanceAllocation {
                        EmployeeLeaveBalanceId = allocation.Balance.Id,
                        Days = allocation.Days
                    });
                }
            }

            context.LeaveApplications.Add(application);
            context.LeaveApprovalHistories.Add(new LeaveApprovalHistory {
                LeaveApplication = application,
                ActionBy = userId.Value,
                Action = LeaveApprovalAction.Submitted,
                CreatedAt = now
            });

            await context.SaveChangesAsync();
            await transaction.CommitAsync();

            var response = await GetApplicationResponseAsync(application.Id);
            return ApiResponse<LeaveApplicationResponseDto>.Success(response!, "Leave application submitted successfully.", 201);
        }
        catch
        {
            await transaction.RollbackAsync();   
            throw;
        }

    }

    public async Task<ApiResponse<LeaveApplicationResponseDto>> UpdateAsync(int id, LeaveApplicationUpdateDto dto)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return ApiResponse<LeaveApplicationResponseDto>.Error("Authenticated user not found.", statusCode: 401);

        var canUpdateOthers = HasPermission(Permissions.LeaveUpdate);

        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {

            // var application = await context.LeaveApplications.FirstOrDefaultAsync(x => x.Id == id && x.EmployeeId == employeeId.Value);
            var applicationQuery = context.LeaveApplications
                .Include(x => x.LeaveType)
                .Include(x => x.Employee)
                .Include(x => x.BalanceAllocations)
                    .ThenInclude(x => x.EmployeeLeaveBalance)
                .Where(x => x.Id == id);

            if (!canUpdateOthers)
            {
                applicationQuery = applicationQuery.Where(x => x.Employee.UserId == userId.Value);
            }

            var application = await applicationQuery.FirstOrDefaultAsync();
            if (application is null)
            {
                return ApiResponse<LeaveApplicationResponseDto>.Error("Leave application not found.", statusCode: 404);
            }

            if (application.Status != LeaveApplicationStatus.Pending)
            {
                return ApiResponse<LeaveApplicationResponseDto>.Error("Only pending leave applications can be updated.", statusCode: 400);
            }
            
            var validationError = ValidateDates(dto.StartDate, dto.EndDate, dto.IsHalfDay, dto.HalfDayPeriod);
            if (validationError is not null)
            {
                return ApiResponse<LeaveApplicationResponseDto>.Error(validationError, statusCode: 400);
            }

            var leaveType = await context.LeaveTypes.FirstOrDefaultAsync(x => x.Id == dto.LeaveTypeId && x.IsActive && !x.IsDeleted);
            if (leaveType is null)
            {
                return ApiResponse<LeaveApplicationResponseDto>.Error("Active leave type not found.", statusCode: 404);
            }

            var overlapExists = await context.LeaveApplications.AnyAsync(x =>
                x.Id != id &&
                x.EmployeeId == application.EmployeeId &&
                x.Status != LeaveApplicationStatus.Rejected &&
                x.Status != LeaveApplicationStatus.Cancelled &&
                x.StartDate <= dto.EndDate &&
                x.EndDate >= dto.StartDate);

            if (overlapExists)
            {
                return ApiResponse<LeaveApplicationResponseDto>.Error("You already have another pending or approved leave application overlapping these dates.", statusCode: 409);
            }

            // Release the original reservation using its stored allocation.
            foreach (var allocation in application.BalanceAllocations)
            {
                allocation.EmployeeLeaveBalance.PendingDays -= allocation.Days;
                allocation.EmployeeLeaveBalance.UpdatedAt = businessTime.UtcNow;
            }

            var newAllocations = await CalculateAllocationsAsync(application.EmployeeId, leaveType, dto.StartDate, dto.EndDate, dto.IsHalfDay);
            if (newAllocations.Error != null)
                return ApiResponse<LeaveApplicationResponseDto>.Error(newAllocations.Error, statusCode: 400);

            // Remove the previous allocation records.
            context.LeaveApplicationBalanceAllocations.RemoveRange(application.BalanceAllocations);
            application.BalanceAllocations.Clear();

            // Apply the newly validated reservations.
            if (leaveType.IsPaid)
            {
                foreach (var allocation in newAllocations.Items)
                {
                    allocation.Balance.PendingDays += allocation.Days;
                    allocation.Balance.UpdatedAt = businessTime.UtcNow;
                    application.BalanceAllocations.Add(new LeaveApplicationBalanceAllocation {
                        EmployeeLeaveBalanceId = allocation.Balance.Id,
                        Days = allocation.Days
                    });
                }
            }

            application.LeaveTypeId = leaveType.Id;
            application.StartDate = dto.StartDate;
            application.EndDate = dto.EndDate;
            application.TotalDays = newAllocations.TotalDays;
            application.IsHalfDay = dto.IsHalfDay;
            application.HalfDayPeriod = dto.IsHalfDay ? dto.HalfDayPeriod : null;
            application.Reason = dto.Reason.Trim();
            application.UpdatedAt = businessTime.UtcNow;
            application.UpdatedBy = userId.Value;

            await context.SaveChangesAsync();
            await transaction.CommitAsync();

            var response = await GetApplicationResponseAsync(application.Id);

            return ApiResponse<LeaveApplicationResponseDto>.Success(response!, "Leave application updated successfully.");
        }
        catch (Exception)
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<ApiResponse<LeaveApplicationResponseDto>> GetByIdAsync(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return ApiResponse<LeaveApplicationResponseDto>.Error("Authenticated user not found.", statusCode: 401);

        var query = context.LeaveApplications.AsNoTracking().Where(x => x.Id == id);

        if (!HasPermission(Permissions.LeaveViewAll))
        {
            query = query.Where(x => x.Employee.UserId == userId.Value);
        }
        var application = await query
            .Include(x => x.Employee)
            .Include(x => x.LeaveType)
            .Include(x => x.ApprovalHistory)
                .ThenInclude(x => x.ActionByUser)
            .FirstOrDefaultAsync();
        if (application is null)
        {
            return ApiResponse<LeaveApplicationResponseDto>.Error("Leave application not found.", statusCode: 404);
        }

        return ApiResponse<LeaveApplicationResponseDto>.Success(MapToResponse(application), "Leave application retrieved successfully.");
    }


    public async Task<ApiResponse<PagedResponseDto<LeaveApplicationResponseDto>>> SearchAsync(LeaveApplicationSearchDto dto)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return ApiResponse<PagedResponseDto<LeaveApplicationResponseDto>>.Error("Authenticated user not found.", statusCode: 401);

        if (dto.Page < 1 || dto.PageSize < 1 || dto.PageSize > 100)
        {
            return ApiResponse<PagedResponseDto<LeaveApplicationResponseDto>>.Error("Page must be at least 1 and page size must be between 1 and 100.");
        }

        if (dto.StartDate.HasValue && dto.EndDate.HasValue && dto.StartDate.Value > dto.EndDate.Value)
        {
            return ApiResponse<PagedResponseDto<LeaveApplicationResponseDto>>.Error("Start date cannot be greater than end date.");
        }

        var query = context.LeaveApplications.AsNoTracking().AsQueryable();
        if (!HasPermission(Permissions.LeaveViewAll))
        {
            var employeeId = await GetEmployeeIdAsync(userId.Value);
            if (employeeId is null)
                return ApiResponse<PagedResponseDto<LeaveApplicationResponseDto>>.Error("Active employee profile not found.", statusCode: 404);

            query = query.Where(x => x.EmployeeId == employeeId.Value);
        }
        else if (dto.EmployeeId.HasValue)
        {
            query = query.Where(x => x.EmployeeId == dto.EmployeeId.Value);
        }
        if (dto.LeaveTypeId.HasValue)
        {
            query = query.Where(x => x.LeaveTypeId == dto.LeaveTypeId.Value);
        }

        if (dto.Status.HasValue)
        {
            query = query.Where(x => x.Status == dto.Status.Value);
        }

        if (dto.StartDate.HasValue)
        {
            query = query.Where(x => x.EndDate >= dto.StartDate.Value);
        }

        if (dto.EndDate.HasValue)
        {
            query = query.Where(x => x.StartDate <= dto.EndDate.Value);
        }
        var totalRecords = await query.CountAsync();
        var applications = await query
            .OrderByDescending(x => x.AppliedAt)
            .Skip((dto.Page - 1) * dto.PageSize)
            .Take(dto.PageSize)
            .Include(x => x.Employee)
            .Include(x => x.LeaveType)
            .Include(x => x.ApprovalHistory)
                .ThenInclude(x => x.ActionByUser)
            .ToListAsync();

        var items = applications.Select(MapToResponse).ToList();
        var response = new PagedResponseDto<LeaveApplicationResponseDto>
        {
            Items = items,
            PageNumber = dto.Page,
            PageSize = dto.PageSize,
            TotalRecords = totalRecords,
            TotalPages = (int)Math.Ceiling(totalRecords / (double)dto.PageSize)
        };

        return ApiResponse<PagedResponseDto<LeaveApplicationResponseDto>>.Success(response, "Leave applications retrieved successfully.");
    }

    private async Task<int?> GetEmployeeIdAsync(int userId)
    {
        return await context.Employees.Where(x => x.UserId == userId && x.IsActive && !x.IsDeleted).Select(x => (int?)x.Id).FirstOrDefaultAsync();
    }

    private static string? ValidateDates(DateOnly startDate, DateOnly endDate, bool isHalfDay, HalfDayPeriod? halfDayPeriod)
    {
        if (startDate > endDate)
            return "Start date cannot be after end date.";

        if (isHalfDay && startDate != endDate)
            return "Half-day leave must be for a single date.";

        if (isHalfDay && halfDayPeriod == null)
            return "Half-day period is required for half-day leave.";

        if (!isHalfDay && halfDayPeriod != null)
            return "Half-day period must be null for full-day leave.";

        if (halfDayPeriod.HasValue && !Enum.IsDefined(halfDayPeriod.Value))
            return "Invalid half-day period.";

        return null;
    }

    private static IEnumerable<(DateOnly Start, DateOnly End, int Year)> GetYearSegments(DateOnly startDate, DateOnly endDate)
    {
        var currentStart = startDate;
        while (currentStart <= endDate)
        {
            var yearEnd = new DateOnly(currentStart.Year, 12, 31);
            var currentEnd = endDate < yearEnd ? endDate : yearEnd;
            yield return (currentStart, currentEnd, startDate.Year);
            currentStart = currentEnd.AddDays(1);
        }
    }

    private async Task<LeaveApplicationResponseDto?> GetApplicationResponseAsync(int id, int? employeeId = null)
    {
        var query = context.LeaveApplications.AsNoTracking().Where(x => x.Id == id);
        if (employeeId.HasValue)
        {
            query = query.Where(x => x.EmployeeId == employeeId.Value);
        }

        var application = await query
            .Include(x => x.Employee)
            .Include(x => x.LeaveType)
            .Include(x => x.ApprovalHistory)
                .ThenInclude(x => x.ActionByUser)
            .FirstOrDefaultAsync();

        return application is null ? null : MapToResponse(application);
    }

    private static LeaveApplicationResponseDto MapToResponse(LeaveApplication application)
    {
        return new LeaveApplicationResponseDto
        {
            Id = application.Id,
            EmployeeId = application.EmployeeId,
            EmployeeName = application.Employee.Name,
            EmployeeEmail = application.Employee.Email,
            LeaveTypeId = application.LeaveTypeId,
            LeaveTypeName = application.LeaveType.Name,
            LeaveTypeCode = application.LeaveType.Code,
            IsHalfDay = application.IsHalfDay,
            HalfDayPeriod = application.HalfDayPeriod,
            StartDate = application.StartDate,
            EndDate = application.EndDate,
            TotalDays = application.TotalDays,
            Reason = application.Reason,
            Status = application.Status,
            AppliedAt = application.AppliedAt,
            UpdatedAt = application.UpdatedAt,
            ApprovalHistory = application.ApprovalHistory.OrderBy(x => x.CreatedAt).Select(x => new LeaveApprovalHistoryDto {
                Id = x.Id,
                ActionBy = x.ActionBy,
                ActionByName = x.ActionByUser.Name,
                Action = x.Action,
                Remarks = x.Remarks,
                CreatedAt = x.CreatedAt
            }).ToList()
        };
    }

    private sealed class BalanceAllocationItem
    {
        public required LeaveBalance Balance { get; init; }
        public decimal Days { get; init; }
    }

    private sealed class AllocationResult
    {
        public decimal TotalDays { get; init; }
        public List<BalanceAllocationItem> Items { get; init; } = [];
        public string? Error { get; init; }
    }

    private async Task<AllocationResult> CalculateAllocationsAsync(int employeeId, LeaveType leaveType, DateOnly startDate, DateOnly endDate, bool isHalfDay)
    {
        decimal totalDays = 0;
        var items = new List<BalanceAllocationItem>();
        var yearSegments = GetYearSegments(startDate, endDate);
        foreach (var segment in yearSegments)
        {
            var days = await workingDayCalculator.CalculateAsync(segment.Start, segment.End,isHalfDay && startDate == endDate);
            totalDays += days;
            if (!leaveType.IsPaid || days == 0)
                continue;

            var balance = await context.LeaveBalance.FirstOrDefaultAsync(x =>
                    x.EmployeeId == employeeId &&
                    x.LeaveTypeId == leaveType.Id &&
                    x.Year == segment.Year);

            if (balance == null)
            {
                return new AllocationResult
                {
                    Error = $"Leave balance not found for year {segment.Year}."
                };
            }

            // Account for existing reservations and any old reservation
            // already released by UpdateAsync.
            if (balance.AvailableDays < days)
            {
                return new AllocationResult
                {
                    Error = $"Insufficient leave balance for year {segment.Year}. " + $"Available: {balance.AvailableDays}, Required: {days}."
                };
            }

            items.Add(new BalanceAllocationItem {
                Balance = balance,
                Days = days
            });
        }

        if (totalDays <= 0)
        {
            return new AllocationResult
            {
                Error = "The selected date range contains no working days."
            };
        }

        return new AllocationResult
        {
            TotalDays = totalDays,
            Items = items
        };
    }
}