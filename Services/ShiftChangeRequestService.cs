using System.Security.Claims;
using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.DTOs.ShiftChangeRequest;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Models.Responses;
using EmployeeManagement.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Services;

public class ShiftChangeRequestService : IShiftChangeRequestService
{
    private readonly AppDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IShiftAssignmentService _shiftAssignmentService;
    private readonly IBusinessTimeService _businessTime;

    public ShiftChangeRequestService(
        AppDbContext context,
        IHttpContextAccessor httpContextAccessor,
        IShiftAssignmentService shiftAssignmentService,
        IBusinessTimeService businessTime)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _shiftAssignmentService = shiftAssignmentService;
        _businessTime = businessTime;
    }

    public async Task<ApiResponse<ShiftChangeRequestResponseDto>> CreateAsync(ShiftChangeRequestCreateDto dto)
    {
        var userId = GetCurrentUserId();

        if (userId == null)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("Authenticated user not found.", statusCode: 401);

        if (dto.RequestedShiftId <= 0)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("Please select a valid shift.");

        if (dto.EffectiveFrom == default)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("Effective from date is required.");

        if (dto.EffectiveFrom < _businessTime.Today)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("Effective from date cannot be in the past.");

        var reason = dto.Reason?.Trim();

        if (string.IsNullOrWhiteSpace(reason))
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("Reason is required.");

        if (reason.Length > 1000)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("Reason cannot exceed 1000 characters.");

        var employee = await _context.Employees.FirstOrDefaultAsync(x => x.UserId == userId && x.IsActive && !x.IsDeleted);

        if (employee == null)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("Active employee profile not found.", statusCode: 404);

        var shift = await _context.Shifts
            .FirstOrDefaultAsync(x =>
                x.Id == dto.RequestedShiftId &&
                x.IsActive &&
                !x.IsDeleted);

        if (shift == null)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("Active shift not found.", statusCode: 404);

        var hasPendingRequest = await _context.ShiftChangeRequests
            .AnyAsync(x =>
                x.EmployeeId == employee.Id &&
                x.Status == ShiftChangeRequestStatus.Pending);

        if (hasPendingRequest)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("You already have a pending shift change request.");

        var currentAssignment = await _context.EmployeeShiftAssignments
            .FirstOrDefaultAsync(x =>
                x.EmployeeId == employee.Id &&
                x.EffectiveFrom <= dto.EffectiveFrom &&
                (x.EffectiveTo == null || x.EffectiveTo >= dto.EffectiveFrom));

        if (currentAssignment?.ShiftId == dto.RequestedShiftId)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("The requested shift is already assigned for the selected date.");

        var request = new ShiftChangeRequest
        {
            EmployeeId = employee.Id,
            RequestedShiftId = dto.RequestedShiftId,
            EffectiveFrom = dto.EffectiveFrom,
            Reason = reason,
            Status = ShiftChangeRequestStatus.Pending,
            CreatedAt = _businessTime.UtcNow
        };

        _context.ShiftChangeRequests.Add(request);
        await _context.SaveChangesAsync();

        var response = await GetResponseAsync(request.Id);

        return ApiResponse<ShiftChangeRequestResponseDto>.Success(
            response!,
            "Shift change request submitted successfully.");
    }

    public async Task<ApiResponse<List<ShiftChangeRequestResponseDto>>> GetMyRequestsAsync()
    {
        var userId = GetCurrentUserId();

        if (userId == null)
            return ApiResponse<List<ShiftChangeRequestResponseDto>>.Error("Authenticated user not found.", statusCode: 401);

        var employeeId = await _context.Employees
            .Where(x => x.UserId == userId && !x.IsDeleted)
            .Select(x => (int?)x.Id)
            .FirstOrDefaultAsync();

        if (employeeId == null)
            return ApiResponse<List<ShiftChangeRequestResponseDto>>.Error("Employee profile not found.", statusCode: 404);

        var requests = await _context.ShiftChangeRequests
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.RequestedShift)
            .Where(x => x.EmployeeId == employeeId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return ApiResponse<List<ShiftChangeRequestResponseDto>>.Success(
            requests.Select(MapToResponse).ToList(),
            "Your shift change requests retrieved successfully.");
    }

    public async Task<ApiResponse<List<ShiftChangeRequestResponseDto>>> SearchAsync(ShiftChangeRequestSearchDto dto)
    {
        if (dto.FromDate.HasValue && dto.ToDate.HasValue && dto.FromDate > dto.ToDate)
        {
            return ApiResponse<List<ShiftChangeRequestResponseDto>>.Error("From date cannot be greater than to date.");
        }

        if (dto.EmployeeId is <= 0 || dto.RequestedShiftId is <= 0)
            return ApiResponse<List<ShiftChangeRequestResponseDto>>.Error("Invalid employee or shift filter.");

        IQueryable<ShiftChangeRequest> query = _context.ShiftChangeRequests
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.RequestedShift);

        if (dto.EmployeeId.HasValue)
            query = query.Where(x => x.EmployeeId == dto.EmployeeId.Value);

        if (dto.RequestedShiftId.HasValue)
            query = query.Where(x => x.RequestedShiftId == dto.RequestedShiftId.Value);

        if (dto.Status.HasValue)
            query = query.Where(x => x.Status == dto.Status.Value);

        if (dto.FromDate.HasValue)
            query = query.Where(x => x.EffectiveFrom >= dto.FromDate.Value);

        if (dto.ToDate.HasValue)
            query = query.Where(x => x.EffectiveFrom <= dto.ToDate.Value);

        if (!string.IsNullOrWhiteSpace(dto.Keyword))
        {
            var keyword = dto.Keyword.Trim().ToLower();

            query = query.Where(x =>
                x.Employee.Name.ToLower().Contains(keyword) ||
                x.RequestedShift.Name.ToLower().Contains(keyword) ||
                x.RequestedShift.Code.ToLower().Contains(keyword));
        }

        var requests = await query.OrderByDescending(x => x.CreatedAt).ToListAsync();

        return ApiResponse<List<ShiftChangeRequestResponseDto>>.Success(
            requests.Select(MapToResponse).ToList(),
            "Shift change requests retrieved successfully.");
    }

    public async Task<ApiResponse<ShiftChangeRequestResponseDto>> ApproveAsync(int id, ShiftChangeRequestReviewDto dto)
    {
        var reviewerId = GetCurrentUserId();
        if (reviewerId is null)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("Authenticated user not found.", statusCode: 401);

        var remarks = dto.ReviewRemarks?.Trim();
        if (remarks?.Length > 500)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("Review remarks cannot exceed 500 characters.");

        var result = await _shiftAssignmentService.ApplyApprovedRequestAsync(
            id,
            reviewerId.Value,
            remarks);

        if (result.Data is null)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error(result.Message, statusCode: result.StatusCode);

        var response = await GetResponseAsync(id);
        if (response is null)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("Approved request could not be retrieved.", statusCode: 500);

        return ApiResponse<ShiftChangeRequestResponseDto>.Success(response, "Shift change request approved and assignment updated successfully.");
    }

    public async Task<ApiResponse<ShiftChangeRequestResponseDto>> RejectAsync(int id, ShiftChangeRequestReviewDto dto)
    {
        var reviewerId = GetCurrentUserId();

        if (reviewerId == null)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("Authenticated user not found.", statusCode: 401);

        var remarks = dto.ReviewRemarks?.Trim();

        if (remarks?.Length > 500)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("Review remarks cannot exceed 500 characters.");

        var request = await _context.ShiftChangeRequests.FirstOrDefaultAsync(x => x.Id == id);

        if (request == null)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("Shift change request not found.", statusCode: 404);

        if (request.Status != ShiftChangeRequestStatus.Pending)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("Only pending requests can be rejected.");

        request.Status = ShiftChangeRequestStatus.Rejected;
        request.ReviewedAt = _businessTime.UtcNow;
        request.ReviewedBy = reviewerId;
        request.ReviewRemarks = remarks;

        await _context.SaveChangesAsync();

        var response = await GetResponseAsync(request.Id);
        return ApiResponse<ShiftChangeRequestResponseDto>.Success(response!, "Shift change request rejected successfully.");
    }

    public async Task<ApiResponse<ShiftChangeRequestResponseDto>> CancelAsync(int id)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("Authenticated user not found.", statusCode: 401);

        var employeeId = await _context.Employees
            .Where(x => x.UserId == userId && !x.IsDeleted)
            .Select(x => (int?)x.Id)
            .FirstOrDefaultAsync();

        if (employeeId == null)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("Employee profile not found.", statusCode: 404);

        var request = await _context.ShiftChangeRequests.FirstOrDefaultAsync(x =>x.Id == id && x.EmployeeId == employeeId);

        if (request == null)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("Shift change request not found.", statusCode: 404);

        if (request.Status != ShiftChangeRequestStatus.Pending)
            return ApiResponse<ShiftChangeRequestResponseDto>.Error("Only pending requests can be cancelled.");

        request.Status = ShiftChangeRequestStatus.Cancelled;
        request.CancelledAt = _businessTime.UtcNow;

        await _context.SaveChangesAsync();
        var response = await GetResponseAsync(request.Id);

        return ApiResponse<ShiftChangeRequestResponseDto>.Success(response!, "Shift change request cancelled successfully.");
    }

    private async Task<ShiftChangeRequestResponseDto?> GetResponseAsync(int id)
    {
        var request = await _context.ShiftChangeRequests
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.RequestedShift)
            .FirstOrDefaultAsync(x => x.Id == id);

        return request == null ? null : MapToResponse(request);
    }

    private static ShiftChangeRequestResponseDto MapToResponse(ShiftChangeRequest request)
    {
        return new ShiftChangeRequestResponseDto
        {
            Id = request.Id,
            EmployeeId = request.EmployeeId,
            EmployeeName = request.Employee.Name,
            RequestedShiftId = request.RequestedShiftId,
            RequestedShiftName = request.RequestedShift.Name,
            RequestedShiftCode = request.RequestedShift.Code,
            StartTime = request.RequestedShift.StartTime,
            EndTime = request.RequestedShift.EndTime,
            IsOvernight = request.RequestedShift.IsOvernight,
            EffectiveFrom = request.EffectiveFrom,
            Reason = request.Reason,
            Status = request.Status,
            CreatedAt = request.CreatedAt,
            ReviewedAt = request.ReviewedAt,
            ReviewedBy = request.ReviewedBy,
            ReviewRemarks = request.ReviewRemarks,
            CancelledAt = request.CancelledAt
        };
    }

    private int? GetCurrentUserId()
    {
        var userId = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userId, out var id) ? id : null;
    }
}