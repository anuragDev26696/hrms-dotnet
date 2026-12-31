using EmployeeManagement.Api.Authorization.Policies;
using EmployeeManagement.Api.DTOs.EmployeeShiftAssignment;
using EmployeeManagement.Api.DTOs.ShiftAssignment;
using EmployeeManagement.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EmployeeShiftAssignmentController : ControllerBase
{
    private readonly IShiftAssignmentService _service;

    public EmployeeShiftAssignmentController(IShiftAssignmentService service)
    {
        _service = service;
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.ShiftAssignmentCreate)]
    public async Task<IActionResult> Assign(ShiftAssignmentCreateDto dto)
    {
        var response = await _service.AssignAsync(dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpGet("employee/{employeeId:int}/history")]
    [Authorize(Policy = AuthorizationPolicies.ShiftAssignmentView)]
    public async Task<IActionResult> GetHistory(int employeeId)
    {
        var response = await _service.GetHistoryAsync(employeeId);
        return StatusCode(response.StatusCode, response);
    }

    [HttpGet("employee/{employeeId:int}/current")]
    [Authorize(Policy = AuthorizationPolicies.ShiftAssignmentView)]
    public async Task<IActionResult> GetCurrent(int employeeId,[FromQuery] DateOnly? date)
    {
        var response = await _service.GetCurrentAsync(employeeId, date);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPost("roster")]
    [Authorize(Policy = AuthorizationPolicies.ShiftAssignmentView)]
    public async Task<IActionResult> GetRoster([FromBody] EmployeeShiftRosterDto dto)
    {
        var response = await _service.GetRosterAsync(dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpGet("employee/{employeeId:int}/audit-history")]
    [Authorize(Policy = AuthorizationPolicies.ShiftAssignmentView)]
    public async Task<IActionResult> GetAuditHistory(int employeeId)
    {
        var response = await _service.GetAuditHistoryAsync(employeeId);
        return StatusCode(response.StatusCode, response);
    }
}