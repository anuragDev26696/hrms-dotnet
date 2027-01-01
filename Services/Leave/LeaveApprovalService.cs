using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.DTOs.Leave.LeaveApproval;
using EmployeeManagement.Api.DTOs.Leave.LeaveApplication;
using EmployeeManagement.Api.Interfaces.Leave;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using EmployeeManagement.Api.Models.Responses;
using System.Security.Claims;
using System.Data;

namespace EmployeeManagement.Api.Services.Leave;

public class LeaveApprovalService(AppDbContext context, IHttpContextAccessor httpContextAccessor, IBusinessTimeService businessTime) : ILeaveApprovalService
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

    public async Task<ApiResponse<LeaveApplicationResponseDto>> ApproveAsync(int id, LeaveApproveDto dto)
    {
        var userId = GetCurrentUserId();

        if (userId is null)
            return ApiResponse<LeaveApplicationResponseDto>.Error("Authenticated user not found.", statusCode: 401);
        
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var application = await context.LeaveApplications.FirstOrDefaultAsync(x => x.Id == id);
        if (application is null)
        {
            return ApiResponse<LeaveApplicationResponseDto>.Error("Leave application not found.", statusCode: 404);
        }

        if (application.Status != LeaveApplicationStatus.Pending)
        {
            return ApiResponse<LeaveApplicationResponseDto>.Error("Only pending leave applications can be approved.", statusCode: 400);
        }

        var adjustmentError = await AdjustBalanceAsync(application, LeaveApplicationStatus.Approved);
        if (adjustmentError is not null)
        {
            return ApiResponse<LeaveApplicationResponseDto>.Error(adjustmentError, statusCode: 409);
        }

        var now = businessTime.UtcNow;
        application.Status = LeaveApplicationStatus.Approved;
        application.UpdatedAt = now;
        application.UpdatedBy = userId.Value;

        context.LeaveApprovalHistories.Add(new LeaveApprovalHistory
        {
            LeaveApplicationId = application.Id,
            ActionBy = userId.Value,
            Action = LeaveApprovalAction.Approved,
            Remarks = dto.Remarks?.Trim(),
            CreatedAt = now
        });

        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        var response = await GetApplicationResponseAsync(application.Id);
        return ApiResponse<LeaveApplicationResponseDto>.Success(response!, "Leave application approved successfully.");
    }

    public async Task<ApiResponse<LeaveApplicationResponseDto>> RejectAsync(int id, LeaveRejectDto dto)
    {
        var userId = GetCurrentUserId();

        if (userId is null)
            return ApiResponse<LeaveApplicationResponseDto>.Error("Authenticated user not found.", statusCode: 401);
        
        await using var transaction = await context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var application = await context.LeaveApplications.FirstOrDefaultAsync(x => x.Id == id);
        if (application is null)
        {
            return ApiResponse<LeaveApplicationResponseDto>.Error("Leave application not found.", statusCode: 404);
        }

        if (application.Status != LeaveApplicationStatus.Pending)
        {
            return ApiResponse<LeaveApplicationResponseDto>.Error("Only pending leave applications can be rejected.", statusCode: 400);
        }

        var adjustmentError = await AdjustBalanceAsync(application, LeaveApplicationStatus.Rejected);
        if (adjustmentError is not null)
        {
            return ApiResponse<LeaveApplicationResponseDto>.Error(adjustmentError, statusCode: 409);
        }

        var now = businessTime.UtcNow;
        application.Status = LeaveApplicationStatus.Rejected;
        application.UpdatedAt = now;
        application.UpdatedBy = userId.Value;

        context.LeaveApprovalHistories.Add(new LeaveApprovalHistory
        {
            LeaveApplicationId = application.Id,
            ActionBy = userId.Value,
            Action = LeaveApprovalAction.Rejected,
            Remarks = dto.Remarks.Trim(),
            CreatedAt = now
        });

        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        var response = await GetApplicationResponseAsync(application.Id);
        return ApiResponse<LeaveApplicationResponseDto>.Success(response!, "Leave application rejected successfully.");
    }

    public async Task<ApiResponse<LeaveApplicationResponseDto>> CancelAsync(int id, LeaveCancelDto dto)
    {
        var userId = GetCurrentUserId();

        if (userId is null)
            return ApiResponse<LeaveApplicationResponseDto>.Error("Authenticated user not found.", statusCode: 401);

        var canCancelOthers = HasPermission(Permissions.LeaveCancel);
        var applicationQuery = context.LeaveApplications.Where(x => x.Id == id);
        if (!canCancelOthers)
        {
            var employeeId = await context.Employees.Where(x => x.UserId == userId.Value && x.IsActive && !x.IsDeleted).Select(x => (int?)x.Id).FirstOrDefaultAsync();
            if (employeeId is null)
                return ApiResponse<LeaveApplicationResponseDto>.Error("Active employee profile not found.", statusCode: 404);

            applicationQuery = applicationQuery.Where(x => x.EmployeeId == employeeId.Value);
        }
        
        await using var transaction = await context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var application = await applicationQuery.FirstOrDefaultAsync();
        if (application is null)
        {
            return ApiResponse<LeaveApplicationResponseDto>.Error("Leave application not found.", statusCode: 404);
        }

        if (application.Status != LeaveApplicationStatus.Pending && application.Status != LeaveApplicationStatus.Approved)
        {
            return ApiResponse<LeaveApplicationResponseDto>.Error("Only pending or approved leave applications can be cancelled.", statusCode: 400);
        }

        var adjustmentError = await AdjustBalanceAsync(application, LeaveApplicationStatus.Cancelled);
        if (adjustmentError is not null)
        {
            return ApiResponse<LeaveApplicationResponseDto>.Error(adjustmentError, statusCode: 409);
        }

        var now = businessTime.UtcNow;

        application.Status = LeaveApplicationStatus.Cancelled;
        application.UpdatedAt = now;
        application.UpdatedBy = userId.Value;

        context.LeaveApprovalHistories.Add(new LeaveApprovalHistory
        {
            LeaveApplicationId = application.Id,
            ActionBy = userId.Value,
            Action = LeaveApprovalAction.Cancelled,
            Remarks = dto.Remarks?.Trim(),
            CreatedAt = now
        });

        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        var response = await GetApplicationResponseAsync(application.Id);

        return ApiResponse<LeaveApplicationResponseDto>.Success(response!, "Leave application cancelled successfully.");
    }

    private async Task<string?> AdjustBalanceAsync(LeaveApplication application, LeaveApplicationStatus targetStatus)
    {
        var leaveType = await context.LeaveTypes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == application.LeaveTypeId);
        if (leaveType is null)
            return "Leave type not found.";

        // Unpaid leave does not affect paid leave balances.
        if (!leaveType.IsPaid)
            return null;

        var allocations = await context.LeaveApplicationBalanceAllocations.Include(l => l.EmployeeLeaveBalance).Where(l => l.LeaveApplicationId == application.Id).ToListAsync();
        if(allocations.Count < 1)
            return "Leave balance allocation records not found.";

        foreach (var allocation in allocations)
        {
            var balance = allocation.EmployeeLeaveBalance;
            if (balance is null)
                return "Employee leave balance not found.";

            switch (targetStatus)
            {
                case LeaveApplicationStatus.Approved:
                case LeaveApplicationStatus.Rejected:
                    if (balance.PendingDays < allocation.Days)
                        return $"Pending leave balance is inconsistent for year {balance.Year}.";
                    break;

                case LeaveApplicationStatus.Cancelled
                    when application.Status == LeaveApplicationStatus.Pending:

                    if (balance.PendingDays < allocation.Days)
                        return $"Pending leave balance is inconsistent for year {balance.Year}.";
                    break;

                case LeaveApplicationStatus.Cancelled
                    when application.Status == LeaveApplicationStatus.Approved:

                    if (balance.UsedDays < allocation.Days)
                        return $"Used leave balance is inconsistent for year {balance.Year}.";
                    break;
            }
        }

        var now = businessTime.UtcNow;
        foreach (var allocation in allocations)
        {
            var balance = allocation.EmployeeLeaveBalance;

            switch (targetStatus)
            {
                case LeaveApplicationStatus.Approved:
                    balance.PendingDays -= allocation.Days;
                    balance.UsedDays += allocation.Days;
                    break;

                case LeaveApplicationStatus.Rejected:
                    balance.PendingDays -= allocation.Days;
                    break;

                case LeaveApplicationStatus.Cancelled
                    when application.Status == LeaveApplicationStatus.Pending:

                    balance.PendingDays -= allocation.Days;
                    break;

                case LeaveApplicationStatus.Cancelled
                    when application.Status == LeaveApplicationStatus.Approved:

                    balance.UsedDays -= allocation.Days;
                    break;
            }

            balance.UpdatedAt = now;
        }

        return null;
    }

    private async Task<LeaveApplicationResponseDto?> GetApplicationResponseAsync(int id)
    {
        var application = await context.LeaveApplications
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.LeaveType)
            .Include(x => x.ApprovalHistory)
                .ThenInclude(x => x.ActionByUser)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (application is null)
        {
            return null;
        }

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
            ApprovalHistory = application.ApprovalHistory
                .OrderBy(x => x.CreatedAt)
                .Select(x => new LeaveApprovalHistoryDto
                {
                    Id = x.Id,
                    ActionBy = x.ActionBy,
                    ActionByName = x.ActionByUser.Name,
                    Action = x.Action,
                    Remarks = x.Remarks,
                    CreatedAt = x.CreatedAt
                })
                .ToList()
        };
    }
}