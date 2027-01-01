namespace EmployeeManagement.Api.Services.Interfaces;

public interface IBusinessTimeService
{
    // Current UTC timestamp
    DateTime UtcNow { get; }

    // Current Indian Standard Time
    DateTime IstNow { get; }

    // Current business date in IST
    DateOnly Today { get; }

    // Convert UTC DateTime to IST
    DateTime ToIst(DateTime utcDateTime);

    // Convert DateTimeOffset to IST
    DateTime ToIst(DateTimeOffset dateTimeOffset);

    // Convert IST date and time to UTC
    DateTime ToUtc(DateOnly date, TimeOnly time);
}