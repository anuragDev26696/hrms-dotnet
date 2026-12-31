namespace EmployeeManagement.Api.Interfaces.Leave;

public interface IWorkingDayCalculator
{
    Task<decimal> CalculateAsync(DateOnly startDate, DateOnly endDate, bool isHalfDay = false);
}