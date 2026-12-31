using EmployeeManagement.Api.Authorization.Policies;
using EmployeeManagement.Api.DTOs.Shift;
using EmployeeManagement.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ShiftController : ControllerBase
{
    private readonly IShiftService _shiftService;

    public ShiftController(IShiftService shiftService)
    {
        _shiftService = shiftService;
    }

    [HttpPost("search")]
    [Authorize(Policy = AuthorizationPolicies.ShiftView)]
    public async Task<IActionResult> Search(ShiftSearchDto dto)
    {
        var response = await _shiftService.SearchAsync(dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = AuthorizationPolicies.ShiftView)]
    public async Task<IActionResult> GetById(int id)
    {
        var response = await _shiftService.GetByIdAsync(id);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.ShiftCreate)]
    public async Task<IActionResult> Create(ShiftCreateDto dto)
    {
        var response = await _shiftService.CreateAsync(dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AuthorizationPolicies.ShiftUpdate)]
    public async Task<IActionResult> Update(int id, ShiftUpdateDto dto)
    {
        var response = await _shiftService.UpdateAsync(id, dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Policy = AuthorizationPolicies.ShiftStatusChange)]
    public async Task<IActionResult> UpdateStatus(int id, ShiftStatusUpdateDto dto)
    {
        var response = await _shiftService.UpdateStatusAsync(id, dto);
        return StatusCode(response.StatusCode, response);
    }
}
