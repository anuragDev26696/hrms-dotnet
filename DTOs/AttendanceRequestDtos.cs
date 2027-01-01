using System.ComponentModel.DataAnnotations;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Services.Interfaces;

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

        if (CheckInAt != default && CheckOutAt != default && CheckOutAt <= CheckInAt)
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

        if (Sessions is null || Sessions.Count == 0)
            yield break;

        var businessTime = validationContext.GetService(typeof(IBusinessTimeService)) as IBusinessTimeService ?? throw new InvalidOperationException("IBusinessTimeService is not available.");

        var validSessions = Sessions
            .Where(x =>
                x.CheckInAt != default &&
                x.CheckOutAt != default &&
                x.CheckOutAt > x.CheckInAt)
            .OrderBy(x => x.CheckInAt)
            .ToList();

        foreach (var session in validSessions)
        {
            var checkInDate = DateOnly.FromDateTime(businessTime.ToIst(session.CheckInAt));
            var checkOutDate = DateOnly.FromDateTime(businessTime.ToIst(session.CheckOutAt));

            if (checkInDate != AttendanceDate || checkOutDate != AttendanceDate)
            {
                yield return new ValidationResult(
                    "Session check-in and check-out must fall on the attendance date (IST).",
                    [nameof(Sessions)]);
            }
        }

        for (var i = 1; i < validSessions.Count; i++)
        {
            if (validSessions[i].CheckInAt < validSessions[i - 1].CheckOutAt)
            {
                yield return new ValidationResult("Attendance sessions cannot overlap.", [nameof(Sessions)]);

                break;
            }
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