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
public class AttendanceRequestController : ControllerBase
{
    private readonly IAttendanceRequestService _service;

    public AttendanceRequestController(IAttendanceRequestService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult> Create(AttendanceRequestCreateDto dto)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var response = await _service.CreateAsync(userId, dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var canViewAll = User.HasClaim("permission", Permissions.AttendanceRequestViewAll);
        var response = await _service.GetByIdAsync(id, userId, canViewAll);

        return StatusCode(response.StatusCode, response);
    }

    [HttpPost("search")]
    public async Task<IActionResult> Search(AttendanceRequestSearchDto dto)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var canViewAll = User.HasClaim("permission", Permissions.AttendanceRequestViewAll);
        var response = await _service.SearchAsync(dto, userId, canViewAll);

        return StatusCode(response.StatusCode, response);
    }

    [HttpPost("{id:int}/approve")]
    [Authorize(Policy = AuthorizationPolicies.AttendanceRequestApprove)]
    public async Task<IActionResult> Approve(
        int id,
        AttendanceRequestApproveDto dto)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var response = await _service.ApproveAsync(id, userId, dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPost("{id:int}/reject")]
    [Authorize(Policy = AuthorizationPolicies.AttendanceRequestApprove)]
    public async Task<IActionResult> Reject(
        int id,
        AttendanceRequestRejectDto dto)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var response = await _service.RejectAsync(id, userId, dto);
        return StatusCode(response.StatusCode, response);
    }

    private bool TryGetUserId(out int userId)
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
    }
}