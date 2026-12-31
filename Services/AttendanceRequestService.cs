using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.DTOs.Attendance;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Models.Responses;
using EmployeeManagement.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Services;

public class AttendanceRequestService : IAttendanceRequestService
{
    private readonly AppDbContext _context;
    public AttendanceRequestService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ApiResponse<AttendanceRequestResponseDto>> CreateAsync(int userId, AttendanceRequestCreateDto dto)
    {
        var employee = await GetActiveEmployeeAsync(userId);

        if (employee == null)
            return ApiResponse<AttendanceRequestResponseDto>.Error("Employee account not found.", statusCode: 404);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        if (dto.AttendanceDate >= today)
            return ApiResponse<AttendanceRequestResponseDto>.Warning("Attendance correction requests can only be submitted for past dates.");

        var sessions = dto.Sessions.OrderBy(x => x.CheckInAt).ToList();

        if (!AreSessionsValid(sessions, dto.AttendanceDate))
            return ApiResponse<AttendanceRequestResponseDto>.Warning("Sessions contain invalid dates or overlapping times.");

        var attendanceExists = await _context.Attendances.AnyAsync(x =>
            x.EmployeeId == employee.Id &&
            x.AttendanceDate == dto.AttendanceDate);

        if (!attendanceExists)
        {
            // A correction can also be requested for a day
            // when no attendance record was generated.
        }

        var pendingExists = await _context.AttendanceRequests
            .AnyAsync(x =>
                x.EmployeeId == employee.Id &&
                x.AttendanceDate == dto.AttendanceDate &&
                x.Status == AttendanceRequestStatus.Pending);

        if (pendingExists)
            return ApiResponse<AttendanceRequestResponseDto>.Warning("A pending attendance request already exists for this date.");

        var now = DateTime.UtcNow;

        var request = new AttendanceRequest
        {
            EmployeeId = employee.Id,
            AttendanceDate = dto.AttendanceDate,
            Reason = dto.Reason.Trim(),
            Status = AttendanceRequestStatus.Pending,
            AppliedAt = now,
            Sessions = sessions.Select((x, index) =>
                new AttendanceRequestSession
                {
                    SessionNumber = index + 1,
                    CheckInAt = x.CheckInAt.UtcDateTime,
                    CheckOutAt = x.CheckOutAt.UtcDateTime,
                    EndReason = x.EndReason
                }).ToList()
        };

        _context.AttendanceRequests.Add(request);

        try
        {
            await _context.SaveChangesAsync();

            return ApiResponse<AttendanceRequestResponseDto>.Success(
                MapResponse(request, employee.Name),
                "Attendance correction request submitted successfully.",
                201);
        }
        catch (DbUpdateException)
        {
            return ApiResponse<AttendanceRequestResponseDto>.Error("Unable to submit the request. A pending request may already exist.");
        }
    }

    public async Task<ApiResponse<AttendanceRequestResponseDto>> GetByIdAsync(
        int id,
        int userId,
        bool canViewAll)
    {
        var query = _context.AttendanceRequests
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.Sessions)
            .AsQueryable();

        if (!canViewAll)
        {
            var employee = await GetActiveEmployeeAsync(userId);

            if (employee == null)
                return ApiResponse<AttendanceRequestResponseDto>.Error("Employee account not found.", statusCode: 404);

            query = query.Where(x => x.EmployeeId == employee.Id);
        }

        var request = await query.FirstOrDefaultAsync(x => x.Id == id);

        if (request == null)
            return ApiResponse<AttendanceRequestResponseDto>.Error("Attendance request not found.", statusCode: 404);

        return ApiResponse<AttendanceRequestResponseDto>.Success(MapResponse(request, request.Employee.Name));
    }

    public async Task<ApiResponse<PagedResponseDto<AttendanceRequestResponseDto>>> SearchAsync(
        AttendanceRequestSearchDto dto,
        int userId,
        bool canViewAll)
    {
        var query = _context.AttendanceRequests
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.Sessions)
            .AsQueryable();

        if (!canViewAll)
        {
            var employee = await GetActiveEmployeeAsync(userId);

            if (employee == null)
                return ApiResponse<PagedResponseDto<AttendanceRequestResponseDto>>.Error("Employee account not found.", statusCode: 404);

            query = query.Where(x => x.EmployeeId == employee.Id);
        }
        else if (dto.EmployeeId.HasValue)
        {
            query = query.Where(x => x.EmployeeId == dto.EmployeeId.Value);
        }

        if (dto.AttendanceDate.HasValue)
            query = query.Where(x => x.AttendanceDate == dto.AttendanceDate.Value);

        if (dto.FromDate.HasValue)
            query = query.Where(x => x.AttendanceDate >= dto.FromDate.Value);

        if (dto.ToDate.HasValue)
            query = query.Where(x => x.AttendanceDate <= dto.ToDate.Value);

        if (dto.Status.HasValue)
            query = query.Where(x => x.Status == dto.Status.Value);

        if (!string.IsNullOrWhiteSpace(dto.Keyword))
        {
            var keyword = dto.Keyword.Trim();

            query = query.Where(x =>
                x.Employee.Name.Contains(keyword) ||
                x.Employee.Email.Contains(keyword));
        }

        var totalRecords = await query.CountAsync();
        var pageNumber = Math.Max(dto.PageNumber ?? 1, 1);
        var pageSize = Math.Clamp(dto.PageSize ?? 10, 1, 100);

        var descending = string.Equals(dto.OrderDirection, "asc", StringComparison.OrdinalIgnoreCase) ? false : true;

        query = dto.OrderBy?.ToLowerInvariant() switch
        {
            "attendancedate" => descending
                ? query.OrderByDescending(x => x.AttendanceDate)
                : query.OrderBy(x => x.AttendanceDate),

            "employeename" => descending
                ? query.OrderByDescending(x => x.Employee.Name)
                : query.OrderBy(x => x.Employee.Name),

            "status" => descending
                ? query.OrderByDescending(x => x.Status)
                : query.OrderBy(x => x.Status),

            _ => query.OrderByDescending(x => x.AppliedAt)
        };

        var records = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return ApiResponse<PagedResponseDto<AttendanceRequestResponseDto>>.Success(
            new PagedResponseDto<AttendanceRequestResponseDto>
            {
                Items = records.Select(x => MapResponse(x, x.Employee.Name)).ToList(),
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalRecords = totalRecords,
                TotalPages = (int)Math.Ceiling(totalRecords / (double)pageSize)
            });
    }

    public async Task<ApiResponse<AttendanceRequestResponseDto>> ApproveAsync(
        int id,
        int userId,
        AttendanceRequestApproveDto dto)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        try
        {
            var request = await _context.AttendanceRequests
                .Include(x => x.Employee)
                .Include(x => x.Sessions)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (request == null)
                return ApiResponse<AttendanceRequestResponseDto>.Error("Attendance request not found.", statusCode: 404);

            if (request.Status != AttendanceRequestStatus.Pending)
                return ApiResponse<AttendanceRequestResponseDto>.Warning("Only pending requests can be approved.");

            if (!AreStoredSessionsValid(
                    request.Sessions.OrderBy(x => x.SessionNumber).ToList(),
                    request.AttendanceDate))
            {
                return ApiResponse<AttendanceRequestResponseDto>.Warning("The submitted sessions are invalid.");
            }

            var now = DateTime.UtcNow;

            var attendance = await _context.Attendances
                .Include(x => x.Sessions)
                .FirstOrDefaultAsync(x =>
                    x.EmployeeId == request.EmployeeId &&
                    x.AttendanceDate == request.AttendanceDate);

            if (attendance == null)
            {
                attendance = new Attendance
                {
                    EmployeeId = request.EmployeeId,
                    AttendanceDate = request.AttendanceDate,
                    CreatedAt = now,
                    CreatedBy = userId
                };

                _context.Attendances.Add(attendance);
            }

            // Preserve old sessions for audit; never physically delete them.
            foreach (var oldSession in attendance.Sessions.Where(x => !x.IsSuperseded))
            {
                oldSession.IsSuperseded = true;
                oldSession.SupersededAt = now;
                oldSession.SupersededBy = userId;
                oldSession.UpdatedAt = now;
            }

            foreach (var item in request.Sessions.OrderBy(x => x.SessionNumber))
            {
                attendance.Sessions.Add(new AttendanceSession
                {
                    SessionNumber = item.SessionNumber,
                    CheckInAt = item.CheckInAt,
                    CheckOutAt = item.CheckOutAt,
                    EndReason = item.EndReason,
                    Source = AttendanceSource.Employee,
                    AttendanceRequestId = request.Id,
                    CreatedAt = now
                });
            }

            attendance.Status = AttendanceStatus.Present;
            attendance.UpdatedAt = now;
            attendance.UpdatedBy = userId;

            request.Status = AttendanceRequestStatus.Approved;
            request.ReviewedAt = now;
            request.ReviewedBy = userId;
            request.ReviewRemarks = dto.ReviewRemarks?.Trim();

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return ApiResponse<AttendanceRequestResponseDto>.Success(
                MapResponse(request, request.Employee.Name),
                "Attendance correction request approved successfully.");
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            return ApiResponse<AttendanceRequestResponseDto>.Error("Unable to approve the attendance request.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<ApiResponse<AttendanceRequestResponseDto>> RejectAsync(
        int id,
        int userId,
        AttendanceRequestRejectDto dto)
    {
        var request = await _context.AttendanceRequests
            .Include(x => x.Employee)
            .Include(x => x.Sessions)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (request == null)
            return ApiResponse<AttendanceRequestResponseDto>.Error("Attendance request not found.", statusCode: 404);

        if (request.Status != AttendanceRequestStatus.Pending)
            return ApiResponse<AttendanceRequestResponseDto>.Warning("Only pending requests can be rejected.");

        request.Status = AttendanceRequestStatus.Rejected;
        request.ReviewedAt = DateTime.UtcNow;
        request.ReviewedBy = userId;
        request.ReviewRemarks = dto.ReviewRemarks.Trim();

        await _context.SaveChangesAsync();

        return ApiResponse<AttendanceRequestResponseDto>.Success(
            MapResponse(request, request.Employee.Name),
            "Attendance correction request rejected.");
    }

    private Task<Employee?> GetActiveEmployeeAsync(int userId)
    {
        return _context.Employees.FirstOrDefaultAsync(x =>
            x.UserId == userId &&
            x.IsActive &&
            !x.IsDeleted);
    }

    private static bool AreSessionsValid(IReadOnlyList<AttendanceRequestSessionDto> sessions, DateOnly date)
    {
        if (sessions.Count == 0)
            return false;

        DateTimeOffset? previousCheckOut = null;

        foreach (var session in sessions)
        {
            if (session.CheckInAt == default ||
                session.CheckOutAt == default ||
                session.CheckOutAt <= session.CheckInAt)
                return false;

            if (DateOnly.FromDateTime(session.CheckInAt.Date) != date ||
                DateOnly.FromDateTime(session.CheckOutAt.Date) != date)
                return false;

            if (previousCheckOut.HasValue &&
                session.CheckInAt < previousCheckOut.Value)
                return false;

            previousCheckOut = session.CheckOutAt;
        }

        return true;
    }

    private static bool AreStoredSessionsValid(IReadOnlyList<AttendanceRequestSession> sessions, DateOnly date)
    {
        if (sessions.Count == 0)
            return false;

        DateTime? previousCheckOut = null;

        foreach (var session in sessions)
        {
            if (session.CheckOutAt <= session.CheckInAt)
                return false;

            if (DateOnly.FromDateTime(session.CheckInAt) != date ||
                DateOnly.FromDateTime(session.CheckOutAt) != date)
                return false;

            if (previousCheckOut.HasValue &&
                session.CheckInAt < previousCheckOut.Value)
                return false;

            previousCheckOut = session.CheckOutAt;
        }

        return true;
    }

    private static AttendanceRequestResponseDto MapResponse(AttendanceRequest request, string employeeName)
    {
        return new AttendanceRequestResponseDto
        {
            Id = request.Id,
            EmployeeId = request.EmployeeId,
            EmployeeName = employeeName,
            AttendanceDate = request.AttendanceDate,
            Reason = request.Reason,
            Status = request.Status,
            AppliedAt = request.AppliedAt,
            ReviewedAt = request.ReviewedAt,
            ReviewedBy = request.ReviewedBy,
            ReviewRemarks = request.ReviewRemarks,
            Sessions = request.Sessions
                .OrderBy(x => x.SessionNumber)
                .Select(x => new AttendanceRequestSessionResponseDto
                {
                    Id = x.Id,
                    SessionNumber = x.SessionNumber,
                    CheckInAt = x.CheckInAt,
                    CheckOutAt = x.CheckOutAt,
                    EndReason = x.EndReason
                }).ToList()
        };
    }
}
