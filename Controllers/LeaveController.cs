using EmployeeManagement.Api.Authorization.Policies;
using EmployeeManagement.Api.DTOs.Leave.LeaveApplication;
using EmployeeManagement.Api.DTOs.Leave.LeaveApproval;
using EmployeeManagement.Api.Interfaces.Leave;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LeaveController : ControllerBase
{
    private readonly ILeaveApplicationService _service;
    private readonly ILeaveApprovalService _approvalService;
    public LeaveController(ILeaveApplicationService service, ILeaveApprovalService approvalService)
    {
        _service = service;
        _approvalService = approvalService;
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var response = await _service.GetByIdAsync(id);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPost]
    public async Task<IActionResult> Apply([FromBody] LeaveApplicationCreateDto dto)
    {
        var response = await _service.CreateAsync(dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPost("search")]
    public async Task<IActionResult> Search([FromBody] LeaveApplicationSearchDto dto)
    {
        var response = await _service.SearchAsync(dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, LeaveApplicationUpdateDto dto)
    {
        var response = await _service.UpdateAsync(id, dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPost("{id:int}/approve")]
    [Authorize(Policy = AuthorizationPolicies.LeaveApprove)]
    public async Task<IActionResult> Approve(int id, LeaveApproveDto dto)
    {
        var response = await _approvalService.ApproveAsync(id, dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPost("{id:int}/reject")]
    [Authorize(Policy = AuthorizationPolicies.LeaveApprove)]
    public async Task<IActionResult> Reject(int id, LeaveRejectDto dto)
    {
        var response = await _approvalService.RejectAsync(id, dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id, LeaveCancelDto dto)
    {
        var response = await _approvalService.CancelAsync(id, dto);
        return StatusCode(response.StatusCode, response);
    }
}
