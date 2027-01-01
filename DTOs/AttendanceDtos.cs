using System.ComponentModel.DataAnnotations;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Services.Interfaces;

namespace EmployeeManagement.Api.DTOs.Attendance;

public class AttendanceCheckInDto
{
    [MaxLength(500)]
    public string? Remarks { get; set; }
}

public class AttendanceCheckOutDto
{
    public AttendanceSessionEndReason? EndReason { get; set; }
    [MaxLength(500)]
    public string? Remarks { get; set; }
}

public class AttendanceManualSessionDto : IValidatableObject
{
    public DateTimeOffset CheckInAt { get; set; }
    public DateTimeOffset CheckOutAt { get; set; }
    public AttendanceSessionEndReason? EndReason { get; set; }

    [MaxLength(500)]
    public string? Remarks { get; set; }
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CheckInAt == default)
        {
            yield return new ValidationResult("Check-in time is required.", [nameof(CheckInAt)]);
        }

        if (CheckOutAt == default)
        {
            yield return new ValidationResult("Check-out time is required.", [nameof(CheckOutAt)]);
        }

        if (CheckOutAt <= CheckInAt)
        {
            yield return new ValidationResult("Check-out time must be later than check-in time.", [nameof(CheckOutAt)]);
        }

        if (EndReason.HasValue && !Enum.IsDefined(EndReason.Value))
        {
            yield return new ValidationResult("Invalid session end reason.", [nameof(EndReason)]);
        }
    }
}

public class AttendanceManualMarkDto : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int EmployeeId { get; set; }
    public DateOnly AttendanceDate { get; set; }
    public AttendanceStatus Status { get; set; }
    [MaxLength(500)]
    public string? Remarks { get; set; }
    public List<AttendanceManualSessionDto> Sessions { get; set; } = [];
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var requiresSessions = Status == AttendanceStatus.Present || Status == AttendanceStatus.HalfDay;

        if (requiresSessions && Sessions.Count == 0)
        {
            yield return new ValidationResult("At least one session is required for Present or HalfDay attendance.", [nameof(Sessions)]);
        }

        if (!requiresSessions && Sessions.Count > 0)
        {
            yield return new ValidationResult("Sessions are not allowed for this attendance status.", [nameof(Sessions)]);
        }

        if (AttendanceDate == default)
        {
            yield return new ValidationResult("Attendance date is required.", [nameof(AttendanceDate)]);
        }

        if (!Enum.IsDefined(Status))
        {
            yield return new ValidationResult("Invalid attendance status.", [nameof(Status)]);
        }

        var businessTime = validationContext.GetService(
            typeof(IBusinessTimeService)) as IBusinessTimeService
            ?? throw new InvalidOperationException("IBusinessTimeService is not available.");

        var sessionErrors = AttendanceDtoValidation.ValidateSessions(
            Sessions,
            AttendanceDate,
            businessTime);

        foreach (var error in sessionErrors)
            yield return error;
    }
}

public class AttendanceSessionResponseDto
{
    public int Id { get; set; }
    public int SessionNumber { get; set; }
    public DateTime CheckInAt { get; set; }
    public DateTime? CheckOutAt { get; set; }
    public AttendanceSessionEndReason? EndReason { get; set; }
    public AttendanceSource Source { get; set; }
    public string? Remarks { get; set; }
    public int? AttendanceRequestId { get; set; }
}

public class AttendanceResponseDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = null!;
    public DateOnly AttendanceDate { get; set; }
    public AttendanceStatus Status { get; set; }
    public string? Remarks { get; set; }
    public DateTime? FirstCheckInAt { get; set; }
    public DateTime? LastCheckOutAt { get; set; }
    public int WorkedMinutes { get; set; }
    public int BreakMinutes { get; set; }
    public bool IsCurrentlyCheckedIn { get; set; }
    public List<AttendanceSessionResponseDto> Sessions { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class AttendanceSearchDto : SearchRequestDto
{
    public int? EmployeeId { get; set; }
    public DateOnly? AttendanceDate { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public AttendanceStatus? Status { get; set; }
}

internal static class AttendanceDtoValidation
{
    public static IEnumerable<ValidationResult> ValidateSessions(
        IReadOnlyList<AttendanceManualSessionDto> sessions,
        DateOnly attendanceDate,
        IBusinessTimeService businessTime)
    {
        if (sessions.Count == 0)
            yield break;

        DateTimeOffset? previousCheckOut = null;

        for (var i = 0; i < sessions.Count; i++)
        {
            var session = sessions[i];

            if (session.CheckInAt == default ||
                session.CheckOutAt == default ||
                session.CheckOutAt <= session.CheckInAt)
            {
                continue;
            }

            var checkInDate = DateOnly.FromDateTime(businessTime.ToIst(session.CheckInAt));
            var checkOutDate = DateOnly.FromDateTime(businessTime.ToIst(session.CheckOutAt));

            if (checkInDate != attendanceDate || checkOutDate != attendanceDate)
            {
                yield return new ValidationResult($"Session {i + 1} must fall within the attendance date.", [nameof(sessions)]);
            }

            if (previousCheckOut.HasValue && session.CheckInAt < previousCheckOut.Value)
            {
                yield return new ValidationResult($"Session {i + 1} overlaps the previous session or is not in chronological order.", [nameof(sessions)]);
            }
            previousCheckOut = session.CheckOutAt;
        }
    }
}