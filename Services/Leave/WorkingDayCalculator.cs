using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.Interfaces.Leave;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Services.Leave;

public class WorkingDayCalculator(AppDbContext context) : IWorkingDayCalculator
{
    public async Task<decimal> CalculateAsync(DateOnly startDate, DateOnly endDate, bool isHalfDay = false)
    {
        if (startDate > endDate)
        {
            throw new ArgumentException("Start date cannot be greater than end date.");
        }

        if (isHalfDay && startDate != endDate)
        {
            throw new ArgumentException("Half-day leave must have the same start and end date.");
        }

        var holidays = await context.Holidays.AsNoTracking().Where(h => h.IsActive && !h.IsDeleted && h.Date >= startDate && h.Date <= endDate).Select(h => h.Date).ToHashSetAsync();
        if (isHalfDay)
        {
            return IsWorkingDay(startDate, holidays) ? 0.5m : 0m;
        }

        decimal totalDays = 0;

        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            if (IsWorkingDay(date, holidays))
            {
                totalDays++;
            }
        }

        return totalDays;
    }

    private static bool IsWorkingDay(DateOnly date, HashSet<DateOnly> holidays)
    {
        var dayOfWeek = date.DayOfWeek;
        return dayOfWeek != DayOfWeek.Saturday && dayOfWeek != DayOfWeek.Sunday && !holidays.Contains(date);
    }
}