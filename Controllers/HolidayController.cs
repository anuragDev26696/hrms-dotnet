using EmployeeManagement.Api.Authorization.Policies;
using EmployeeManagement.Api.DTOs.Leave.Holiday;
using EmployeeManagement.Api.Interfaces.Leave;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class HolidayController : ControllerBase
{
    private readonly IHolidayService _service;
    public HolidayController(IHolidayService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetByYear([FromQuery] int year)
    {
        var response = await _service.GetByYearAsync(year);
        return StatusCode(response.StatusCode, response);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var response = await _service.GetByIdAsync(id);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.HolidayManage)]
    public async Task<IActionResult> Create(HolidayCreateDto dto)
    {
        var response = await _service.CreateAsync(dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AuthorizationPolicies.HolidayManage)]
    public async Task<IActionResult> Update(int id, HolidayUpdateDto dto)
    {
        var response = await _service.UpdateAsync(id, dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = AuthorizationPolicies.HolidayManage)]
    public async Task<IActionResult> Delete(int id)
    {
        var response = await _service.DeleteAsync(id);
        return StatusCode(response.StatusCode, response);
    }
}
