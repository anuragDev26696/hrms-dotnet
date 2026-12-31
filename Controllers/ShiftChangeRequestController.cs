using EmployeeManagement.Api.Authorization.Policies;
using EmployeeManagement.Api.DTOs.ShiftChangeRequest;
using EmployeeManagement.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ShiftChangeRequestController : ControllerBase
{
    private readonly IShiftChangeRequestService _service;

    public ShiftChangeRequestController(IShiftChangeRequestService service)
    {
        _service = service;
    }

    // Employee: submit request
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.ShiftChangeRequestCreate)]
    public async Task<IActionResult> Create(
        [FromBody] ShiftChangeRequestCreateDto dto)
    {
        var response = await _service.CreateAsync(dto);

        return StatusCode(response.StatusCode, response);
    }

    // Employee: own request history
    [HttpGet("my")]
    [Authorize(Policy = AuthorizationPolicies.ShiftChangeRequestViewOwn)]
    public async Task<IActionResult> GetMyRequests()
    {
        var response = await _service.GetMyRequestsAsync();

        return StatusCode(response.StatusCode, response);
    }

    // Admin: search all employee requests
    [HttpPost("search")]
    [Authorize(Policy = AuthorizationPolicies.ShiftChangeRequestViewAll)]
    public async Task<IActionResult> Search(
        [FromBody] ShiftChangeRequestSearchDto dto)
    {
        var response = await _service.SearchAsync(dto);

        return StatusCode(response.StatusCode, response);
    }

    // Admin: approve request
    [HttpPatch("{id:int}/approve")]
    [Authorize(Policy = AuthorizationPolicies.ShiftChangeRequestReview)]
    public async Task<IActionResult> Approve(
        int id,
        [FromBody] ShiftChangeRequestReviewDto dto)
    {
        var response = await _service.ApproveAsync(id, dto);

        return StatusCode(response.StatusCode, response);
    }

    // Admin: reject request
    [HttpPatch("{id:int}/reject")]
    [Authorize(Policy = AuthorizationPolicies.ShiftChangeRequestReview)]
    public async Task<IActionResult> Reject(
        int id,
        [FromBody] ShiftChangeRequestReviewDto dto)
    {
        var response = await _service.RejectAsync(id, dto);

        return StatusCode(response.StatusCode, response);
    }

    // Employee: cancel own pending request
    [HttpPatch("{id:int}/cancel")]
    [Authorize(Policy = AuthorizationPolicies.ShiftChangeRequestViewOwn)]
    public async Task<IActionResult> Cancel(int id)
    {
        var response = await _service.CancelAsync(id);

        return StatusCode(response.StatusCode, response);
    }
}