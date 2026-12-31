using EmployeeManagement.Api.Authorization.Policies;
using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class RoleController : ControllerBase
{
    private readonly IRoleService _roleService;
    public RoleController(IRoleService roleService)
    {
        _roleService = roleService;
    }

    [Authorize(Policy = AuthorizationPolicies.RoleView)]
    [HttpGet]
    public async Task<IActionResult> GetRoles()
    {
        var result = await _roleService.GetAllAsync();
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AuthorizationPolicies.RoleView)]
    [HttpGet("{roleId:int}/permissions")]
    public async Task<IActionResult> GetRolePermissions(int roleId)
    {
        var result = await _roleService.GetPermissionsAsync(roleId);
        return StatusCode(result.StatusCode, result);
    }
    
    [Authorize(Policy = AuthorizationPolicies.RoleUpdate)]
    [HttpPut("{roleId:int}/permissions")]
    public async Task<IActionResult> UpdateRolePermissions(int roleId, RolePermissionsUpdateDto dto)
    {
        var result = await _roleService.UpdatePermissionsAsync(roleId, dto);
        return StatusCode(result.StatusCode, result);
    }
}