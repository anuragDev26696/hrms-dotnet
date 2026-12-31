using EmployeeManagement.Api.Authorization.Policies;
using EmployeeManagement.Api.DTOs.Leave.LeavePolicy;
using EmployeeManagement.Api.Interfaces.Leave;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LeavePolicyController : ControllerBase
{
    private readonly ILeavePolicyService _service;
    public LeavePolicyController(ILeavePolicyService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? year)
    {
        var response = await _service.GetAllAsync(year);
        return StatusCode(response.StatusCode, response);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var response = await _service.GetByIdAsync(id);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.LeavePolicyManage)]
    public async Task<IActionResult> Create(LeavePolicyCreateDto dto)
    {
        var response = await _service.CreateAsync(dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AuthorizationPolicies.LeavePolicyManage)]
    public async Task<IActionResult> Update(int id, LeavePolicyUpdateDto dto)
    {
        var response = await _service.UpdateAsync(id, dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = AuthorizationPolicies.LeavePolicyManage)]
    public async Task<IActionResult> Delete(int id)
    {
        var response = await _service.DeleteAsync(id);
        return StatusCode(response.StatusCode, response);
    }
}
