using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Models.Responses;

public interface ILeaveCreditService
{
    Task<ApiResponse<int>> ProcessYearlyCreditsAsync(int year);
    Task<ApiResponse<int>> ProcessMonthlyCreditsAsync(int year, int month);
}