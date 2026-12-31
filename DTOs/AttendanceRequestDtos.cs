using System.ComponentModel.DataAnnotations;
using EmployeeManagement.Api.Models;

namespace EmployeeManagement.Api.DTOs.Attendance;

public class AttendanceRequestSessionDto : IValidatableObject
{
    public DateTimeOffset CheckInAt { get; set; }
    public DateTimeOffset CheckOutAt { get; set; }
    public AttendanceSessionEndReason? EndReason { get; set; }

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

public class AttendanceRequestCreateDto : IValidatableObject
{
    public DateOnly AttendanceDate { get; set; }
    [Required]
    [StringLength(1000, MinimumLength = 5)]
    public string Reason { get; set; } = null!;
    [Required]
    [MinLength(1, ErrorMessage = "At least one session is required.")]
    public List<AttendanceRequestSessionDto> Sessions { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AttendanceDate == default)
        {
            yield return new ValidationResult("Attendance date is required.", [nameof(AttendanceDate)]);
        }

        if (Sessions.Count == 0)
            yield break;

        DateTimeOffset? previousCheckOut = null;

        for (var i = 0; i < Sessions.Count; i++)
        {
            var session = Sessions[i];

            if (session.CheckInAt == default ||
                session.CheckOutAt == default ||
                session.CheckOutAt <= session.CheckInAt)
            {
                continue;
            }

            if (DateOnly.FromDateTime(session.CheckInAt.Date) != AttendanceDate ||
                DateOnly.FromDateTime(session.CheckOutAt.Date) != AttendanceDate)
            {
                yield return new ValidationResult($"Session {i + 1} must fall within the attendance date.", [nameof(Sessions)]);
            }

            if (previousCheckOut.HasValue && session.CheckInAt < previousCheckOut.Value)
            {
                yield return new ValidationResult($"Session {i + 1} overlaps the previous session or is not in chronological order.", [nameof(Sessions)]);
            }

            previousCheckOut = session.CheckOutAt;
        }
    }
}

public class AttendanceRequestApproveDto
{
    [MaxLength(500)]
    public string? ReviewRemarks { get; set; }
}

public class AttendanceRequestRejectDto
{
    [Required]
    [StringLength(500, MinimumLength = 3)]
    public string ReviewRemarks { get; set; } = null!;
}

public class AttendanceRequestSessionResponseDto
{
    public int Id { get; set; }
    public int SessionNumber { get; set; }
    public DateTime CheckInAt { get; set; }
    public DateTime CheckOutAt { get; set; }
    public AttendanceSessionEndReason? EndReason { get; set; }
}

public class AttendanceRequestResponseDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = null!;
    public DateOnly AttendanceDate { get; set; }
    public string Reason { get; set; } = null!;
    public AttendanceRequestStatus Status { get; set; }
    public DateTime AppliedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public int? ReviewedBy { get; set; }
    public string? ReviewedByName { get; set; }
    public string? ReviewRemarks { get; set; }
    public List<AttendanceRequestSessionResponseDto> Sessions { get; set; } = [];
}


public class AttendanceRequestSearchDto : SearchRequestDto
{
    public int? EmployeeId { get; set; }
    public DateOnly? AttendanceDate { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public AttendanceRequestStatus? Status { get; set; }
}
