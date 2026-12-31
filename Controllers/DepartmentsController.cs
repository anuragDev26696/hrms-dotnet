using EmployeeManagement.Api.Authorization;
using EmployeeManagement.Api.DTOs.Department;
using EmployeeManagement.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DepartmentController : ControllerBase
{
    private readonly IDepartmentService _departmentService;

    public DepartmentController(IDepartmentService departmentService)
    {
        _departmentService = departmentService;
    }

    [HttpPost("search")]
    [Authorize(Policy = "DepartmentView")]
    public async Task<IActionResult> GetAll([FromBody] DepartmentSearchDTO dto)
    {
        var response = await _departmentService.GetAllAsync(dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = "DepartmentView")]
    public async Task<IActionResult> GetById(int id)
    {
        var response = await _departmentService.GetByIdAsync(id);

        return StatusCode(response.StatusCode, response);
    }

    [HttpPost]
    [Authorize(Policy = "DepartmentCreate")]
    public async Task<IActionResult> Create(
        [FromBody] CreateDepartmentDto request)
    {
        var response = await _departmentService.CreateAsync(request);

        return StatusCode(response.StatusCode, response);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "DepartmentUpdate")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] CreateDepartmentDto request)
    {
        var response = await _departmentService.UpdateAsync(id, request);

        return StatusCode(response.StatusCode, response);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "DepartmentDelete")]
    public async Task<IActionResult> Delete(int id)
    {
        var response = await _departmentService.DeleteAsync(id);

        return StatusCode(response.StatusCode, response);
    }

    [HttpPatch("{id:int}/restore")]
    [Authorize(Policy = "DepartmentUpdate")]
    public async Task<IActionResult> Restore(int id)
    {
        var response = await _departmentService.RestoreAsync(id);
        return StatusCode(response.StatusCode, response);
    }
}