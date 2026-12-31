using EmployeeManagement.Api.Authorization.Policies;
using EmployeeManagement.Api.DTOs.Leave.LeaveBalance;
using EmployeeManagement.Api.Interfaces.Leave;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LeaveBalanceController : ControllerBase
{
    private readonly ILeaveBalanceService _service;
    private readonly ILeaveCreditService _creditService;
    public LeaveBalanceController(ILeaveBalanceService service, ILeaveCreditService creditService)
    {
        _service = service;
        _creditService = creditService;
    }

    [HttpPost("search")]
    public async Task<IActionResult> Search(LeaveBalanceSearchDto dto)
    {
        var response = await _service.SearchAsync(dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPost("generate/{year:int}")]
    [Authorize(Policy = AuthorizationPolicies.LeaveBalanceManage)]
    public async Task<IActionResult> GenerateAnnualBalances(int year)
    {
        var response = await _service.GenerateAnnualBalancesAsync(year);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPost("credits/yearly")]
    [Authorize(Policy = AuthorizationPolicies.LeaveBalanceManage)]
    public async Task<IActionResult> ProcessYearlyCredits([FromBody] LeaveYearlyCreditDto dto)
    {
        var response = await _creditService.ProcessYearlyCreditsAsync(dto.Year);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPost("credits/monthly")]
    [Authorize(Policy = AuthorizationPolicies.LeaveBalanceManage)]
    public async Task<IActionResult> ProcessMonthlyCredits([FromBody] LeaveMonthlyCreditDto dto)
    {
        var response = await _creditService.ProcessMonthlyCreditsAsync(dto.Year, dto.Month);
        return StatusCode(response.StatusCode, response);
    }
}
