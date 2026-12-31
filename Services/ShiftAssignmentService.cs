using System.Data;
using System.Security.Claims;
using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.DTOs.EmployeeShiftAssignment;
using EmployeeManagement.Api.DTOs.ShiftAssignment;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Models.Responses;
using EmployeeManagement.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Services;

public class ShiftAssignmentService : IShiftAssignmentService
{
    private readonly AppDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ShiftAssignmentService(
        AppDbContext context,
        IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    private int? CurrentUserId
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(value, out var id) ? id : null;
        }
    }

    public Task<ApiResponse<ShiftAssignmentResponseDto>> AssignAsync(ShiftAssignmentCreateDto dto)
    {
        return ApplyChangeAsync(dto, ShiftAssignmentChangeSource.Admin);
    }

    public async Task<ApiResponse<ShiftAssignmentResponseDto>> ApplyChangeAsync(
        ShiftAssignmentCreateDto dto,
        ShiftAssignmentChangeSource source,
        int? shiftChangeRequestId = null)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        try
        {
            var result = await ApplyChangeWithinTransactionAsync(dto, source, shiftChangeRequestId);

            if (result.Data is null)
                return result;

            await transaction.CommitAsync();

            return result;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<ApiResponse<ShiftAssignmentResponseDto>> ApplyApprovedRequestAsync(
        int shiftChangeRequestId,
        int reviewerId,
        string? reviewRemarks)
    {
        if (shiftChangeRequestId <= 0)
        {
            return ApiResponse<ShiftAssignmentResponseDto>.Error("Invalid shift change request ID.");
        }

        if (reviewerId <= 0)
        {
            return ApiResponse<ShiftAssignmentResponseDto>.Error("Invalid reviewer.");
        }

        if (reviewRemarks?.Length > 500)
        {
            return ApiResponse<ShiftAssignmentResponseDto>.Error("Review remarks cannot exceed 500 characters.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        try
        {
            var request = await _context.ShiftChangeRequests.FirstOrDefaultAsync(x => x.Id == shiftChangeRequestId);

            if (request is null)
            {
                return ApiResponse<ShiftAssignmentResponseDto>.Error("Shift change request not found.", statusCode: 404);
            }

            if (request.Status != ShiftChangeRequestStatus.Pending)
            {
                return ApiResponse<ShiftAssignmentResponseDto>.Error("Only pending requests can be approved.");
            }

            var dto = new ShiftAssignmentCreateDto
            {
                EmployeeId = request.EmployeeId,
                ShiftId = request.RequestedShiftId,
                EffectiveFrom = request.EffectiveFrom,
                Remarks = $"Approved shift change request #{request.Id}"
            };

            var result = await ApplyChangeWithinTransactionAsync(dto, ShiftAssignmentChangeSource.ApprovedRequest, request.Id);

            if (result.Data is null)
                return result;

            var now = DateTime.UtcNow;

            request.Status = ShiftChangeRequestStatus.Approved;
            request.ReviewedAt = now;
            request.ReviewedBy = reviewerId;
            request.ReviewRemarks = reviewRemarks?.Trim();

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return result;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private async Task<ApiResponse<ShiftAssignmentResponseDto>> ApplyChangeWithinTransactionAsync(
        ShiftAssignmentCreateDto dto,
        ShiftAssignmentChangeSource source,
        int? shiftChangeRequestId = null)
    {
        if (dto.EmployeeId <= 0)
        {
            return ApiResponse<ShiftAssignmentResponseDto>.Error("Please select a valid employee.");
        }

        if (dto.ShiftId <= 0)
        {
            return ApiResponse<ShiftAssignmentResponseDto>.Error("Please select a valid shift.");
        }

        if (dto.EffectiveFrom == default)
        {
            return ApiResponse<ShiftAssignmentResponseDto>.Error("Effective from date is required.");
        }

        var remarks = dto.Remarks?.Trim();

        if (remarks?.Length > 500)
        {
            return ApiResponse<ShiftAssignmentResponseDto>.Error("Remarks cannot exceed 500 characters.");
        }

        if (!Enum.IsDefined(source))
        {
            return ApiResponse<ShiftAssignmentResponseDto>.Error("Invalid assignment change source.");
        }

        if (source == ShiftAssignmentChangeSource.ApprovedRequest && shiftChangeRequestId is null or <= 0)
        {
            return ApiResponse<ShiftAssignmentResponseDto>.Error("A valid shift change request is required.");
        }

        var employeeExists = await _context.Employees
            .AnyAsync(x => x.Id == dto.EmployeeId && x.IsActive && !x.IsDeleted);

        if (!employeeExists)
        {
            return ApiResponse<ShiftAssignmentResponseDto>.Error("Employee not found or inactive.", statusCode: 404);
        }

        var shiftExists = await _context.Shifts
            .AnyAsync(x => x.Id == dto.ShiftId && x.IsActive && !x.IsDeleted);

        if (!shiftExists)
        {
            return ApiResponse<ShiftAssignmentResponseDto>.Error("Shift not found or inactive.", statusCode: 404);
        }

        var assignments = await _context.EmployeeShiftAssignments
            .Where(x => x.EmployeeId == dto.EmployeeId)
            .OrderBy(x => x.EffectiveFrom)
            .ToListAsync();

        var exactAssignment = assignments
            .FirstOrDefault(x => x.EffectiveFrom == dto.EffectiveFrom);

        var previousAssignment = assignments
            .Where(x =>
                x.EffectiveFrom < dto.EffectiveFrom &&
                (x.EffectiveTo == null ||
                x.EffectiveTo >= dto.EffectiveFrom))
            .OrderByDescending(x => x.EffectiveFrom)
            .FirstOrDefault();

        var nextAssignment = assignments
            .Where(x => x.EffectiveFrom > dto.EffectiveFrom)
            .OrderBy(x => x.EffectiveFrom)
            .FirstOrDefault();

        var now = DateTime.UtcNow;
        var currentUserId = CurrentUserId;

        ShiftAssignment assignment;

        // Case 1: Assignment already starts on the requested date.
        if (exactAssignment is not null)
        {
            if (exactAssignment.ShiftId == dto.ShiftId)
            {
                return ApiResponse<ShiftAssignmentResponseDto>.Warning("The employee is already assigned to this shift.");
            }

            var previousShiftId = exactAssignment.ShiftId;
            var previousEffectiveTo = exactAssignment.EffectiveTo;

            // Preserve the existing effective date range.
            exactAssignment.ShiftId = dto.ShiftId;
            exactAssignment.Remarks = remarks;
            exactAssignment.UpdatedAt = now;
            exactAssignment.UpdatedBy = currentUserId;

            assignment = exactAssignment;

            AddAudit(
                assignment,
                previousShiftId,
                dto.ShiftId,
                dto.EffectiveFrom,
                previousEffectiveTo,
                exactAssignment.EffectiveTo,
                source,
                shiftChangeRequestId,
                remarks);
        }
        else
        {
            DateOnly? previousEffectiveTo = null;
            int? previousShiftId = null;

            // Case 2: Close the assignment covering the requested date.
            if (previousAssignment is not null)
            {
                previousEffectiveTo = previousAssignment.EffectiveTo;
                previousShiftId = previousAssignment.ShiftId;

                previousAssignment.EffectiveTo = dto.EffectiveFrom.AddDays(-1);

                previousAssignment.UpdatedAt = now;
                previousAssignment.UpdatedBy = currentUserId;

                AddAudit(
                    previousAssignment,
                    previousShiftId,
                    previousShiftId.Value,
                    dto.EffectiveFrom,
                    previousEffectiveTo,
                    previousAssignment.EffectiveTo,
                    source,
                    shiftChangeRequestId,
                    $"Assignment period adjusted. {remarks}".Trim());
            }

            // Case 3: Preserve the next future assignment.
            DateOnly? effectiveTo = nextAssignment is null ? null : nextAssignment.EffectiveFrom.AddDays(-1);

            assignment = new ShiftAssignment
            {
                EmployeeId = dto.EmployeeId,
                ShiftId = dto.ShiftId,
                EffectiveFrom = dto.EffectiveFrom,
                EffectiveTo = effectiveTo,
                Remarks = remarks,
                CreatedAt = now,
                CreatedBy = currentUserId
            };

            _context.EmployeeShiftAssignments.Add(assignment);

            // Generate assignment ID before creating its audit record.
            await _context.SaveChangesAsync();

            AddAudit(
                assignment,
                previousShiftId,
                dto.ShiftId,
                dto.EffectiveFrom,
                previousEffectiveTo,
                effectiveTo,
                source,
                shiftChangeRequestId,
                remarks);
        }

        await _context.SaveChangesAsync();

        var result = await _context.EmployeeShiftAssignments
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.Shift)
            .FirstAsync(x => x.Id == assignment.Id);

        return ApiResponse<ShiftAssignmentResponseDto>.Success(MapToResponse(result), "Shift assignment updated successfully.");
    }

    public async Task<ApiResponse<List<ShiftAssignmentResponseDto>>> GetHistoryAsync(int employeeId)
    {
        if (employeeId <= 0)
        {
            return ApiResponse<List<ShiftAssignmentResponseDto>>.Error("Invalid employee ID.");
        }

        var assignments = await _context.EmployeeShiftAssignments
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.Shift)
            .Where(x => x.EmployeeId == employeeId)
            .OrderByDescending(x => x.EffectiveFrom)
            .ToListAsync();

        var result = assignments.Select(MapToResponse).ToList();
        return ApiResponse<List<ShiftAssignmentResponseDto>>.Success(result, "Shift assignment history retrieved successfully.");
    }

    public async Task<ApiResponse<ShiftAssignmentResponseDto>> GetCurrentAsync(int employeeId, DateOnly? date)
    {
        if (employeeId <= 0)
        {
            return ApiResponse<ShiftAssignmentResponseDto>.Error("Invalid employee ID.");
        }

        var targetDate = date ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var assignment = await _context.EmployeeShiftAssignments
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.Shift)
            .Where(x =>
                x.EmployeeId == employeeId &&
                x.EffectiveFrom <= targetDate &&
                (x.EffectiveTo == null ||
                 x.EffectiveTo >= targetDate))
            .OrderByDescending(x => x.EffectiveFrom)
            .FirstOrDefaultAsync();

        if (assignment is null)
        {
            return ApiResponse<ShiftAssignmentResponseDto>.Error("No shift assignment found for the selected date.", statusCode: 404);
        }
        return ApiResponse<ShiftAssignmentResponseDto>.Success(MapToResponse(assignment));
    }

    public async Task<ApiResponse<List<ShiftAssignmentResponseDto>>> GetRosterAsync(EmployeeShiftRosterDto dto)
    {
        if (dto.FromDate == default || dto.ToDate == default)
        {
            return ApiResponse<List<ShiftAssignmentResponseDto>>.Error("From date and to date are required.");
        }

        if (dto.FromDate > dto.ToDate)
        {
            return ApiResponse<List<ShiftAssignmentResponseDto>>.Error("From date cannot be greater than to date.");
        }

        if (dto.EmployeeId is <= 0 || dto.ShiftId is <= 0)
        {
            return ApiResponse<List<ShiftAssignmentResponseDto>>.Error("Invalid employee or shift filter.");
        }

        var query = _context.EmployeeShiftAssignments
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.Shift)
            .Where(x =>
                x.EffectiveFrom <= dto.ToDate &&
                (x.EffectiveTo == null ||
                 x.EffectiveTo >= dto.FromDate));

        if (dto.EmployeeId.HasValue)
        {
            query = query.Where(x => x.EmployeeId == dto.EmployeeId.Value);
        }

        if (dto.ShiftId.HasValue)
        {
            query = query.Where(x => x.ShiftId == dto.ShiftId.Value);
        }

        var assignments = await query
            .OrderBy(x => x.Employee.Name)
            .ThenBy(x => x.EffectiveFrom)
            .ToListAsync();
        var result = assignments.Select(MapToResponse).ToList();
        return ApiResponse<List<ShiftAssignmentResponseDto>>.Success(result, "Shift roster retrieved successfully.");
    }

    public async Task<ApiResponse<List<ShiftAssignmentHistoryResponseDto>>> GetAuditHistoryAsync(int employeeId)
    {
        if (employeeId <= 0)
        {
            return ApiResponse<List<ShiftAssignmentHistoryResponseDto>>.Error("Invalid employee ID.");
        }

        var history = await _context.ShiftAssignmentHistories
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.PreviousShift)
            .Include(x => x.NewShift)
            .Where(x => x.EmployeeId == employeeId)
            .OrderByDescending(x => x.ChangedAt)
            .ThenByDescending(x => x.Id)
            .ToListAsync();

        var result = history.Select(x => new ShiftAssignmentHistoryResponseDto
            {
                Id = x.Id,
                EmployeeId = x.EmployeeId,
                EmployeeName = x.Employee.Name,
                ShiftAssignmentId = x.ShiftAssignmentId,
                PreviousShiftId = x.PreviousShiftId,
                PreviousShiftName = x.PreviousShift?.Name,
                PreviousShiftCode = x.PreviousShift?.Code,
                NewShiftId = x.NewShiftId,
                NewShiftName = x.NewShift.Name,
                NewShiftCode = x.NewShift.Code,
                EffectiveFrom = x.EffectiveFrom,
                PreviousEffectiveTo = x.PreviousEffectiveTo,
                NewEffectiveTo = x.NewEffectiveTo,
                Source = x.Source,
                ShiftChangeRequestId = x.ShiftChangeRequestId,
                Remarks = x.Remarks,
                ChangedAt = x.ChangedAt,
                ChangedBy = x.ChangedBy
            })
            .ToList();

        return ApiResponse<List<ShiftAssignmentHistoryResponseDto>>.Success(result, "Shift assignment audit history retrieved successfully.");
    }

    private void AddAudit(
        ShiftAssignment assignment,
        int? previousShiftId,
        int newShiftId,
        DateOnly effectiveFrom,
        DateOnly? previousEffectiveTo,
        DateOnly? newEffectiveTo,
        ShiftAssignmentChangeSource source,
        int? shiftChangeRequestId,
        string? remarks)
    {
        _context.ShiftAssignmentHistories.Add(new ShiftAssignmentHistory
            {
                ShiftAssignment = assignment,
                EmployeeId = assignment.EmployeeId,
                PreviousShiftId = previousShiftId,
                NewShiftId = newShiftId,
                EffectiveFrom = effectiveFrom,
                PreviousEffectiveTo = previousEffectiveTo,
                NewEffectiveTo = newEffectiveTo,
                Source = source,
                ShiftChangeRequestId = shiftChangeRequestId,
                Remarks = remarks,
                ChangedAt = DateTime.UtcNow,
                ChangedBy = CurrentUserId
            }
        );
    }

    private static ShiftAssignmentResponseDto MapToResponse(ShiftAssignment assignment)
    {
        return new ShiftAssignmentResponseDto
        {
            Id = assignment.Id,
            EmployeeId = assignment.EmployeeId,
            EmployeeName = assignment.Employee.Name,
            ShiftId = assignment.ShiftId,
            ShiftName = assignment.Shift.Name,
            ShiftCode = assignment.Shift.Code,
            StartTime = assignment.Shift.StartTime,
            EndTime = assignment.Shift.EndTime,
            IsOvernight = assignment.Shift.IsOvernight,
            EffectiveFrom = assignment.EffectiveFrom,
            EffectiveTo = assignment.EffectiveTo,
            Remarks = assignment.Remarks,
            CreatedAt = assignment.CreatedAt,
            UpdatedAt = assignment.UpdatedAt
        };
    }
}
