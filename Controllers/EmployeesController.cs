using EmployeeManagement.Api.DTOs.Employee;
using Microsoft.AspNetCore.Mvc;
using EmployeeManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using EmployeeManagement.Api.Authorization.Policies;
using EmployeeManagement.Api.Models.Responses;

namespace EmployeeManagement.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class EmployeeController : ControllerBase
{
    private readonly IEmployeeService _employeeService;
    public EmployeeController(IEmployeeService service)
    {
        _employeeService = service;
    }

    [Authorize(Policy = AuthorizationPolicies.EmployeeView)]
    [HttpGet]
    public async Task<IActionResult> GetEmployees()
    {
        var result = await _employeeService.GetAllAsync();
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AuthorizationPolicies.EmployeeCreate)]
    [HttpPost]
    public async Task<IActionResult> CreateEmployee(EmployeeCreateDto dto)
    {
        var result = await _employeeService.CreateAsync(dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AuthorizationPolicies.EmployeeView)]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetEmployee(int id)
    {
        var result = await _employeeService.GetByIdAsync(id);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AuthorizationPolicies.EmployeeUpdate)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateEmployee(
        int id,
        EmployeeUpdateDto dto)
    {
        var result = await _employeeService.UpdateAsync(id, dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AuthorizationPolicies.EmployeeDelete)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteEmployee(int id)
    {
        var result = await _employeeService.DeleteAsync(id);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AuthorizationPolicies.EmployeeView)]
    [HttpPost("search")]
    public async Task<IActionResult> SearchEmployee(EmployeeSearchDto dto)
    {
        var result = await _employeeService.SearchAsync(dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AuthorizationPolicies.EmployeeStatusChange)]
    [HttpPatch("{id:int}/account-status")]
    public async Task<IActionResult> SetAccountStatus(int id, [FromBody] EmployeeStatusChangeDto dto)
    {
        var result = await _employeeService.SetAccountStatusAsync(id, dto.IsActive);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AuthorizationPolicies.EmployeeUpdate)]
    [HttpPatch("{id:int}/resign")]
    public async Task<IActionResult> ResignEmployee(int id, [FromBody] EmployeeResignationDto dto)
    {
        var result = await _employeeService.ResignAsync(id, dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AuthorizationPolicies.EmployeeAssignRoles)]
    [HttpPut("{id:int}/roles")]
    public async Task<IActionResult> AssignRoles(int id, [FromBody] EmployeeRoleAssignmentDto dto)
    {
        var response = await _employeeService.AssignRolesAsync(id, dto);
        return StatusCode(response.StatusCode, response);
    }

    [HttpPost("import")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Import(IFormFile file)
    {
        var result = await _employeeService.ImportAsync(file);
        if (!result.Success)
        {
            ApiResponse<object>? res = ApiResponse<object>.Error("Employee import failed.", data: result.Errors);
            return StatusCode(res.StatusCode, res);
        }

        ApiResponse<object>? resolve = ApiResponse<object>.Success(new { ImportedCount = result.ImportedCount }, "Employees imported successfully.");
        return StatusCode(resolve.StatusCode, resolve);
    }
    [HttpGet("export")]
    public async Task<IActionResult> Export()
    {
        var content = await _employeeService.ExportEmployeesAsync();
        var fileName = $"Employees_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx";
        return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",fileName);
    }
}