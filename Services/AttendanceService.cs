using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.DTOs.Attendance;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Models.Responses;
using EmployeeManagement.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Services;

public class AttendanceService : IAttendanceService
{
    private readonly AppDbContext _context;
    private readonly IBusinessTimeService _businessTime;
    public AttendanceService(AppDbContext context, IBusinessTimeService businessTime)
    {
        _context = context;
        _businessTime = businessTime;
    }

    public async Task<ApiResponse<AttendanceResponseDto>> CheckInAsync(int userId, AttendanceCheckInDto dto)
    {
        var employee = await GetActiveEmployeeAsync(userId);

        if (employee == null)
            return ApiResponse<AttendanceResponseDto>.Error("Employee account not found.", statusCode: 404);

        var now = _businessTime.UtcNow;
        var date = _businessTime.Today;

        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var attendance = await _context.Attendances
                .Include(x => x.Sessions)
                .FirstOrDefaultAsync(x =>
                    x.EmployeeId == employee.Id &&
                    x.AttendanceDate == date);

            if (attendance == null)
            {
                attendance = new Attendance
                {
                    EmployeeId = employee.Id,
                    AttendanceDate = date,
                    Status = AttendanceStatus.Present,
                    CreatedAt = now,
                    CreatedBy = userId
                };

                _context.Attendances.Add(attendance);
            }

            var activeSessions = attendance.Sessions
                .Where(x => !x.IsSuperseded)
                .OrderBy(x => x.SessionNumber)
                .ToList();

            if (activeSessions.Any(x => x.CheckOutAt == null))
            {
                return ApiResponse<AttendanceResponseDto>.Warning("You are already checked in.");
            }

            var lastSession = activeSessions.LastOrDefault();

            if (lastSession != null && now <= lastSession.CheckOutAt)
            {
                return ApiResponse<AttendanceResponseDto>.Warning("Check-in time must be later than the previous check-out.");
            }

            var session = new AttendanceSession
            {
                SessionNumber = activeSessions.Count + 1,
                CheckInAt = now,
                Source = AttendanceSource.Employee,
                Remarks = dto.Remarks,
                CreatedAt = now
            };

            attendance.Sessions.Add(session);
            attendance.Status = AttendanceStatus.Present;
            attendance.UpdatedAt = now;
            attendance.UpdatedBy = userId;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return ApiResponse<AttendanceResponseDto>.Success(await BuildResponseAsync(attendance.Id), "Checked in successfully.");
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            return ApiResponse<AttendanceResponseDto>.Error("Unable to check in. Please try again.");
        }
    }

    public async Task<ApiResponse<AttendanceResponseDto>> CheckOutAsync(int userId, AttendanceCheckOutDto dto)
    {
        var employee = await GetActiveEmployeeAsync(userId);

        if (employee == null)
            return ApiResponse<AttendanceResponseDto>.Error("Employee account not found.", statusCode: 404);

        var date = _businessTime.Today;
        var now = _businessTime.UtcNow;

        var attendance = await _context.Attendances
            .Include(x => x.Sessions)
            .FirstOrDefaultAsync(x =>
                x.EmployeeId == employee.Id &&
                x.AttendanceDate == date);

        if (attendance == null)
            return ApiResponse<AttendanceResponseDto>.Warning("No attendance record found for today.", statusCode: 404);

        var openSession = attendance.Sessions
            .Where(x => !x.IsSuperseded && x.CheckOutAt == null)
            .OrderByDescending(x => x.SessionNumber)
            .FirstOrDefault();

        if (openSession == null)
            return ApiResponse<AttendanceResponseDto>.Warning("You are not currently checked in.");

        if (now <= openSession.CheckInAt)
            return ApiResponse<AttendanceResponseDto>.Warning("Check-out time must be later than check-in time.");

        openSession.CheckOutAt = now;
        openSession.EndReason = dto.EndReason;
        openSession.Remarks = dto.Remarks;
        openSession.UpdatedAt = now;

        attendance.UpdatedAt = now;
        attendance.UpdatedBy = userId;

        await _context.SaveChangesAsync();

        return ApiResponse<AttendanceResponseDto>.Success(await BuildResponseAsync(attendance.Id), "Checked out successfully.");
    }

    public async Task<ApiResponse<AttendanceResponseDto>> GetTodayAsync(int userId)
    {
        var employee = await GetActiveEmployeeAsync(userId);
        if (employee == null)
            return ApiResponse<AttendanceResponseDto>.Error("Employee account not found.", statusCode: 404);

        var date = _businessTime.Today;

        var attendanceId = await _context.Attendances
            .Where(x =>
                x.EmployeeId == employee.Id &&
                x.AttendanceDate == date)
            .Select(x => (int?)x.Id)
            .FirstOrDefaultAsync();

        if (attendanceId == null)
            return ApiResponse<AttendanceResponseDto>.Success(null, "No attendance record found for today.");

        return ApiResponse<AttendanceResponseDto>.Success(await BuildResponseAsync(attendanceId.Value));
    }

    public async Task<ApiResponse<PagedResponseDto<AttendanceResponseDto>>> SearchAsync(
        AttendanceSearchDto dto,
        int userId,
        bool canViewAll)
    {
        var query = _context.Attendances
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.Sessions.Where(s => !s.IsSuperseded))
            .AsQueryable();

        if (!canViewAll)
        {
            var employee = await GetActiveEmployeeAsync(userId);
            if (employee == null)
                return ApiResponse<PagedResponseDto<AttendanceResponseDto>>.Error("Employee account not found.", statusCode: 404);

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

        query = ApplySorting(query, dto.OrderBy, dto.OrderDirection);

        var records = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = records.Select(MapResponse).ToList();
        var result = new PagedResponseDto<AttendanceResponseDto>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalRecords = totalRecords,
            TotalPages = (int)Math.Ceiling(totalRecords / (double)pageSize)
        };
        return ApiResponse<PagedResponseDto<AttendanceResponseDto>>.Success(result);
    }

    public async Task<ApiResponse<AttendanceResponseDto>> MarkAttendanceAsync(AttendanceManualMarkDto dto, int userId)
    {
        var employee = await _context.Employees
            .FirstOrDefaultAsync(x =>
                x.Id == dto.EmployeeId &&
                x.IsActive &&
                !x.IsDeleted);

        if (employee == null)
            return ApiResponse<AttendanceResponseDto>.Error("Employee not found.", statusCode: 404);

        var now = _businessTime.UtcNow;
        var sessions = dto.Sessions.OrderBy(x => x.CheckInAt).ToList();

        if (!AreSessionsValid(sessions, dto.AttendanceDate))
            return ApiResponse<AttendanceResponseDto>.Warning("Attendance sessions contain invalid dates or overlapping times.");

        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var attendance = await _context.Attendances
                .Include(x => x.Sessions)
                .FirstOrDefaultAsync(x =>
                    x.EmployeeId == dto.EmployeeId &&
                    x.AttendanceDate == dto.AttendanceDate);

            if (attendance == null)
            {
                attendance = new Attendance
                {
                    EmployeeId = dto.EmployeeId,
                    AttendanceDate = dto.AttendanceDate,
                    CreatedAt = now,
                    CreatedBy = userId
                };

                _context.Attendances.Add(attendance);
            }

            foreach (var oldSession in attendance.Sessions.Where(x => !x.IsSuperseded))
            {
                oldSession.IsSuperseded = true;
                oldSession.SupersededAt = now;
                oldSession.SupersededBy = userId;
            }

            attendance.Status = dto.Status;
            attendance.Remarks = dto.Remarks;
            attendance.UpdatedAt = now;
            attendance.UpdatedBy = userId;

            for (var i = 0; i < sessions.Count; i++)
            {
                var item = sessions[i];

                attendance.Sessions.Add(new AttendanceSession
                {
                    SessionNumber = i + 1,
                    CheckInAt = item.CheckInAt.UtcDateTime,
                    CheckOutAt = item.CheckOutAt.UtcDateTime,
                    EndReason = item.EndReason,
                    Remarks = item.Remarks,
                    Source = AttendanceSource.Admin,
                    CreatedAt = now
                });
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return ApiResponse<AttendanceResponseDto>.Success(await BuildResponseAsync(attendance.Id), "Attendance marked successfully.");
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            return ApiResponse<AttendanceResponseDto>.Error("Unable to mark attendance.");
        }
    }

    private Task<Employee?> GetActiveEmployeeAsync(int userId)
    {
        return _context.Employees.FirstOrDefaultAsync(x =>
            x.UserId == userId &&
            x.IsActive &&
            !x.IsDeleted);
    }

    private async Task<AttendanceResponseDto> BuildResponseAsync(int id)
    {
        var attendance = await _context.Attendances
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.Sessions.Where(s => !s.IsSuperseded))
            .FirstAsync(x => x.Id == id);

        return MapResponse(attendance);
    }

    private AttendanceResponseDto MapResponse(Attendance attendance)
    {
        var sessions = attendance.Sessions
            .Where(x => !x.IsSuperseded)
            .OrderBy(x => x.SessionNumber)
            .ToList();

        var now = _businessTime.UtcNow;

        var workedMinutes = sessions.Sum(x =>
        {
            var end = x.CheckOutAt ?? now;
            return Math.Max(0, (int)(end - x.CheckInAt).TotalMinutes);
        });

        var breakMinutes = 0;

        for (var i = 1; i < sessions.Count; i++)
        {
            var previousEnd = sessions[i - 1].CheckOutAt;

            if (previousEnd.HasValue)
            {
                breakMinutes += Math.Max(0, (int)(sessions[i].CheckInAt - previousEnd.Value).TotalMinutes);
            }
        }

        return new AttendanceResponseDto
        {
            Id = attendance.Id,
            EmployeeId = attendance.EmployeeId,
            EmployeeName = attendance.Employee.Name,
            AttendanceDate = attendance.AttendanceDate,
            Status = attendance.Status,
            Remarks = attendance.Remarks,
            FirstCheckInAt = sessions.FirstOrDefault()?.CheckInAt,
            LastCheckOutAt = sessions.LastOrDefault()?.CheckOutAt,
            WorkedMinutes = workedMinutes,
            BreakMinutes = breakMinutes,
            IsCurrentlyCheckedIn = sessions.Any(x => x.CheckOutAt == null),
            Sessions = sessions.Select(x => new AttendanceSessionResponseDto
            {
                Id = x.Id,
                SessionNumber = x.SessionNumber,
                CheckInAt = x.CheckInAt,
                CheckOutAt = x.CheckOutAt,
                EndReason = x.EndReason,
                Source = x.Source,
                Remarks = x.Remarks,
                AttendanceRequestId = x.AttendanceRequestId,
            }).ToList(),
            CreatedAt = attendance.CreatedAt,
            UpdatedAt = attendance.UpdatedAt
        };
    }

    private bool AreSessionsValid(
        IReadOnlyList<AttendanceManualSessionDto> sessions,
        DateOnly date)
    {
        DateTimeOffset? previousCheckOut = null;

        foreach (var session in sessions)
        {
            if (session.CheckInAt == default ||
                session.CheckOutAt == default ||
                session.CheckOutAt <= session.CheckInAt)
                return false;

            var checkInDate = DateOnly.FromDateTime(_businessTime.ToIst(session.CheckInAt.UtcDateTime));
            var checkOutDate = DateOnly.FromDateTime(_businessTime.ToIst(session.CheckOutAt.UtcDateTime));

            if (checkInDate != date || checkOutDate != date)
                return false;

            if (previousCheckOut.HasValue &&
                session.CheckInAt < previousCheckOut.Value)
                return false;

            previousCheckOut = session.CheckOutAt;
        }

        return true;
    }

    private static IQueryable<Attendance> ApplySorting(
        IQueryable<Attendance> query,
        string? orderBy,
        string? direction)
    {
        var descending = string.Equals(
            direction, "desc", StringComparison.OrdinalIgnoreCase);

        return orderBy?.ToLowerInvariant() switch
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

            _ => query.OrderByDescending(x => x.AttendanceDate)
                .ThenBy(x => x.Employee.Name)
        };
    }
}
