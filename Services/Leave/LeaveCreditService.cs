using System.Data;
using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Models.Responses;
using Microsoft.EntityFrameworkCore;

public class LeaveCreditService : ILeaveCreditService
{
    private readonly AppDbContext _context;

    public LeaveCreditService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ApiResponse<int>> ProcessYearlyCreditsAsync(int year)
    {
        if (year < 1900 || year > 2100)
            return ApiResponse<int>.Error("Invalid year.", statusCode: 400);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var creditedCount = 0;

        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        try
        {
            var leaveTypes = await _context.LeaveTypes
                .AsNoTracking()
                .Where(x => x.IsActive && !x.IsDeleted && x.IsPaid)
                .Select(x => x.Id)
                .ToListAsync();

            foreach (var leaveTypeId in leaveTypes)
            {
                var policy = await GetApplicablePolicyAsync(leaveTypeId, year);
                if (policy == null)
                {
                    Console.WriteLine($"LeaveType {leaveTypeId}: No applicable policy.");
                    continue;
                }

                Console.WriteLine(
                    $"LeaveType: {leaveTypeId}, " +
                    $"Policy: {policy.Id}, " +
                    $"Frequency: {policy.CreditFrequency}, " +
                    $"CreditTiming: {policy.CreditTiming}, " +
                    $"AnnualAllocation: {policy.AnnualAllocation}, " +
                    $"GenderEligibility: {policy.LeaveType.GenderEligibility}");
                if (policy == null || policy.CreditFrequency != LeaveCreditFrequency.Yearly)
                {
                    continue;
                }

                var annualCreditDate = policy.CreditTiming == LeaveCreditTiming.BeginningOfPeriod ? new DateOnly(year, 1, 1) : new DateOnly(year, 12, 31);
                var balances = await _context.LeaveBalance
                    .Include(x => x.Employee)
                    .Where(x => x.LeaveTypeId == leaveTypeId && x.Year == year && x.Employee.IsActive && !x.Employee.IsDeleted)
                    .ToListAsync();

                foreach (var balance in balances)
                {
                    if (!IsGenderEligible(
                        balance.Employee.Gender,
                        policy.LeaveType.GenderEligibility))
                    {
                        continue;
                    }
                    var joiningDate = balance.Employee.JoiningDate;

                    // An employee joining after the processing year must not receive this year's allocation.
                    if (joiningDate.HasValue && joiningDate.Value.Year > year)
                    {
                        continue;
                    }

                    // Employees joining during this year receive their full annual allocation on their joining date.
                    // Existing employees receive it on the configured yearly credit date.
                    var creditDate = joiningDate.HasValue && joiningDate.Value.Year == year ? joiningDate.Value : annualCreditDate;

                    // Do not credit future periods.
                    if (creditDate > today)
                    {
                        continue;
                    }

                    // Month = 0 represents a yearly credit.
                    var alreadyCredited = await _context.LeaveBalanceCredits.AnyAsync(x => x.LeaveBalanceId == balance.Id && x.Year == year && x.Month == 0);

                    if (alreadyCredited)
                    {
                        continue;
                    }

                    balance.AllocatedDays += policy.AnnualAllocation;
                    balance.UpdatedAt = DateTime.UtcNow;

                    _context.LeaveBalanceCredits.Add(
                        new LeaveBalanceCredit
                        {
                            LeaveBalanceId = balance.Id,
                            LeavePolicyId = policy.Id,
                            Year = year,
                            Month = 0,
                            CreditedDays = policy.AnnualAllocation,
                            CreditedAt = DateTime.UtcNow,
                            Remarks = joiningDate.HasValue && joiningDate.Value.Year == year ? "Annual leave credited on employee joining." : "Annual leave credited for the year."
                        });

                    creditedCount++;
                }
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return ApiResponse<int>.Success(creditedCount, "Yearly leave credits processed successfully.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<ApiResponse<int>> ProcessMonthlyCreditsAsync(int year, int month)
    {
        if (year < 1900 || year > 2100)
        {
            return ApiResponse<int>.Error("Invalid year.", statusCode: 400);
        }

        if (month < 1 || month > 12)
        {
            return ApiResponse<int>.Error("Invalid month.", statusCode: 400);
        }

        var today = DateTime.UtcNow.Date;
        var creditedCount = 0;

        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        try
        {
            var leaveTypes = await _context.LeaveTypes
                .AsNoTracking()
                .Where(x => x.IsActive && !x.IsDeleted && x.IsPaid)
                .Select(x => x.Id)
                .ToListAsync();

            foreach (var leaveTypeId in leaveTypes)
            {
                var policy = await GetApplicablePolicyAsync(leaveTypeId, year);
                if (policy == null || policy.CreditFrequency != LeaveCreditFrequency.Monthly)
                {
                    continue;
                }

                var firstDay = new DateTime(year, month, 1);

                var creditDate = policy.CreditTiming == LeaveCreditTiming.BeginningOfPeriod ? firstDay : firstDay.AddMonths(1).AddDays(-1);

                // Do not process a future monthly credit.
                if (creditDate > today)
                {
                    continue;
                }

                var balances = await _context.LeaveBalance
                    .Include(x => x.Employee)
                    .Where(x => x.LeaveTypeId == leaveTypeId && x.Year == year && x.Employee.IsActive && !x.Employee.IsDeleted)
                    .ToListAsync();

                foreach (var balance in balances)
                {
                    if (!IsGenderEligible(balance.Employee.Gender, policy.LeaveType.GenderEligibility))
                    {
                        continue;
                    }
                    var joiningDate = balance.Employee.JoiningDate;

                    // An employee joining after this year cannot receive this year's credit.
                    if (joiningDate.HasValue && joiningDate.Value.Year > year)
                    {
                        continue;
                    }

                    // Do not credit the employee's joining month.
                    // Monthly credit starts from the following month.
                    var firstEligibleMonth = joiningDate.HasValue && joiningDate.Value.Year == year ? joiningDate.Value.Month + 1 : 1;

                    if (month < firstEligibleMonth)
                    {
                        continue;
                    }

                    // Month = 1-12 represents monthly credits.
                    var alreadyCredited = await _context.LeaveBalanceCredits.AnyAsync(x => x.LeaveBalanceId == balance.Id && x.Year == year && x.Month == month);
                    if (alreadyCredited)
                    {
                        continue;
                    }

                    var monthlyDays = Math.Round(policy.AnnualAllocation / 12m, 2, MidpointRounding.AwayFromZero);

                    // Calculate the employee's eligible months.
                    var eligibleMonths = 12 - firstEligibleMonth + 1;

                    // For a full year, preserve the exact annual allocation. For a joining year, credit only the monthly entitlement for eligible months.
                    var targetCredit = eligibleMonths == 12 ? policy.AnnualAllocation : Math.Round(monthlyDays * eligibleMonths, 2, MidpointRounding.AwayFromZero);

                    var previouslyCredited = await _context.LeaveBalanceCredits
                            .Where(x => x.LeaveBalanceId == balance.Id && x.Year == year)
                            .SumAsync(x => (decimal?)x.CreditedDays)
                        ?? 0m;

                    // December receives the remaining entitlement to prevent rounding differences.
                    var creditDays = month == 12 ? targetCredit - previouslyCredited : monthlyDays;
                    creditDays = Math.Round(creditDays, 2, MidpointRounding.AwayFromZero);

                    if (creditDays <= 0)
                    {
                        continue;
                    }

                    balance.AllocatedDays += creditDays;
                    balance.UpdatedAt = DateTime.UtcNow;

                    _context.LeaveBalanceCredits.Add(new LeaveBalanceCredit
                        {
                            LeaveBalanceId = balance.Id,
                            LeavePolicyId = policy.Id,
                            Year = year,
                            Month = month,
                            CreditedDays = creditDays,
                            CreditedAt = DateTime.UtcNow,
                            Remarks = $"Monthly leave credit for {firstDay:MMMM yyyy}."
                        });

                    creditedCount++;
                }
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return ApiResponse<int>.Success(creditedCount, "Monthly leave credits processed successfully.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private async Task<LeavePolicy?> GetApplicablePolicyAsync(int leaveTypeId, int year)
    {
        return await _context.LeavePolicies
            .AsNoTracking()
            .Include(x => x.LeaveType)
            .Where(x => x.LeaveTypeId == leaveTypeId && x.IsActive && x.Year <= year)
            .OrderByDescending(x => x.Year)
            .FirstOrDefaultAsync();
    }

    private static bool IsGenderEligible(string? employeeGender, GenderEligibility eligibility)
    {
        return eligibility switch
        {
            GenderEligibility.All => true,

            GenderEligibility.Male =>
                string.Equals(employeeGender, "Male", StringComparison.OrdinalIgnoreCase),

            GenderEligibility.Female =>
                string.Equals(employeeGender, "Female", StringComparison.OrdinalIgnoreCase),

            _ => false
        };
    }
}