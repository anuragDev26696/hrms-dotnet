using EmployeeManagement.Api.Services.Interfaces;

namespace EmployeeManagement.Api.Services;

public class BusinessTimeService : IBusinessTimeService
{
    private static readonly TimeZoneInfo IndiaTimeZone = ResolveIndiaTimeZone();
    public DateTime UtcNow => DateTime.UtcNow;
    public DateTime IstNow => TimeZoneInfo.ConvertTimeFromUtc(UtcNow, IndiaTimeZone);
    public DateOnly Today => DateOnly.FromDateTime(IstNow);

    public DateTime ToIst(DateTime utcDateTime)
    {
        var utc = utcDateTime.Kind switch
        {
            DateTimeKind.Utc => utcDateTime,
            DateTimeKind.Local => utcDateTime.ToUniversalTime(),
            DateTimeKind.Unspecified => DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc),

            _ => throw new ArgumentOutOfRangeException(nameof(utcDateTime))
        };
        return TimeZoneInfo.ConvertTimeFromUtc(utc, IndiaTimeZone);
    }

    public DateTime ToIst(DateTimeOffset dateTimeOffset)
    {
        return TimeZoneInfo.ConvertTime(dateTimeOffset, IndiaTimeZone).DateTime;
    }

    public DateTime ToUtc(DateOnly date, TimeOnly time)
    {
        var istDateTime = date.ToDateTime(time, DateTimeKind.Unspecified);

        return TimeZoneInfo.ConvertTimeToUtc(istDateTime, IndiaTimeZone);
    }

    private static TimeZoneInfo ResolveIndiaTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
        }
    }
}