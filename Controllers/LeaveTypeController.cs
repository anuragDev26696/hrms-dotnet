
using EmployeeManagement.Api.Authorization.Policies;
using EmployeeManagement.Api.DTOs.Leave.LeaveType;
using EmployeeManagement.Api.Interfaces.Leave;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LeaveTypeController : ControllerBase
{
    private readonly ILeaveTypeService _service;
    public LeaveTypeController(ILeaveTypeService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var response = await _service.GetAllAsync();
        return StatusCode(response.StatusCode, response);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var response = await _service.GetByIdAsync(id);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.LeaveTypeCreate)]
    public async Task<IActionResult> Create(LeaveTypeCreateDto dto)
    {
        var response = await _service.CreateAsync(dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AuthorizationPolicies.LeaveTypeUpdate)]
    public async Task<IActionResult> Update(int id, LeaveTypeUpdateDto dto)
    {
        var response = await _service.UpdateAsync(id, dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = AuthorizationPolicies.LeaveTypeDelete)]
    public async Task<IActionResult> Delete(int id)
    {
        var response = await _service.DeleteAsync(id);
        return StatusCode(response.StatusCode, response);
    }
}
