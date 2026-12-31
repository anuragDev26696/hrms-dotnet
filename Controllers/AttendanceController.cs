using System.Security.Claims;
using EmployeeManagement.Api.Authorization.Policies;
using EmployeeManagement.Api.DTOs.Attendance;
using EmployeeManagement.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AttendanceController : ControllerBase
{
    private readonly IAttendanceService _service;

    public AttendanceController(IAttendanceService service)
    {
        _service = service;
    }

    [HttpPost("check-in")]
    public async Task<IActionResult> CheckIn(AttendanceCheckInDto dto)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var response = await _service.CheckInAsync(userId, dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPost("check-out")]
    public async Task<IActionResult> CheckOut(AttendanceCheckOutDto dto)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var response = await _service.CheckOutAsync(userId, dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpGet("today")]
    public async Task<IActionResult> GetToday()
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var response = await _service.GetTodayAsync(userId);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPost("search")]
    public async Task<IActionResult> Search(AttendanceSearchDto dto)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var canViewAll = User.HasClaim("permission", Permissions.AttendanceViewAll);
        var response = await _service.SearchAsync(dto, userId, canViewAll);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPost("manual")]
    [Authorize(Policy = AuthorizationPolicies.AttendanceManage)]
    public async Task<IActionResult> MarkAttendance(AttendanceManualMarkDto dto)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var response = await _service.MarkAttendanceAsync(dto, userId);
        return StatusCode(response.StatusCode, response);
    }

    private bool TryGetUserId(out int userId)
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
    }
}