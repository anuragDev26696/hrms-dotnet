using EmployeeManagement.Api.Authorization.Policies;
using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class PermissionController : ControllerBase
{
    private readonly IPermissionService _permissionService;

    public PermissionController(IPermissionService permissionService)
    {
        _permissionService = permissionService;
    }

    [Authorize(Policy = AuthorizationPolicies.PermissionCreate)]
    [HttpPost]
    public async Task<IActionResult> CreatePermission(PermissionCreateDto dto)
    {
        var result = await _permissionService.CreateAsync(dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Policy = AuthorizationPolicies.PermissionView)]
    [HttpGet]
    public async Task<IActionResult> GetPermissions()
    {
        var result = await _permissionService.GetAllAsync();
        return StatusCode(result.StatusCode, result);
    }

    // [Authorize(Policy = AuthorizationPolicies.PermissionUpdate)]
    // [HttpPut("{id:int}")]
    // public async Task<IActionResult> UpdatePermission(int id, PermissionCreateDto dto)
    // {
    //     var result = await _permissionService.UpdateAsync(id, dto);
    //     return StatusCode(result.StatusCode, result);
    // }

    [Authorize(Policy = AuthorizationPolicies.PermissionDelete)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeletePermission(int id)
    {
        var result = await _permissionService.DeleteAsync(id);
        return StatusCode(result.StatusCode, result);
    }
}
//eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJodHRwOi8vc2NoZW1hcy54bWxzb2FwLm9yZy93cy8yMDA1LzA1L2lkZW50aXR5L2NsYWltcy9uYW1laWRlbnRpZmllciI6IjIiLCJodHRwOi8vc2NoZW1hcy54bWxzb2FwLm9yZy93cy8yMDA1LzA1L2lkZW50aXR5L2NsYWltcy9lbWFpbGFkZHJlc3MiOiJhcnVuQHlvcG1haWwuY29tIiwiaHR0cDovL3NjaGVtYXMueG1sc29hcC5vcmcvd3MvMjAwNS8wNS9pZGVudGl0eS9jbGFpbXMvbmFtZSI6IkFydW4gZ292aWwiLCJodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dzLzIwMDgvMDYvaWRlbnRpdHkvY2xhaW1zL3JvbGUiOiJBZG1pbiIsInBlcm1pc3Npb24iOlsiRW1wbG95ZWUuVmlldyIsIkVtcGxveWVlLkNyZWF0ZSIsIkVtcGxveWVlLlVwZGF0ZSIsIkVtcGxveWVlLkRlbGV0ZSIsIkRlcGFydG1lbnQuVmlldyIsIkRlcGFydG1lbnQuQ3JlYXRlIiwiRGVwYXJ0bWVudC5VcGRhdGUiLCJEZXBhcnRtZW50LkRlbGV0ZSJdLCJleHAiOjE3OTAwMTMzMTUsImlzcyI6IkVtcGxveWVlTWFuYWdlbWVudC5BcGkiLCJhdWQiOiJFbXBsb3llZU1hbmFnZW1lbnQuQ2xpZW50In0._aXTU2J5EqQp36LAMi_AEGXcfQVA0MIcU9Ryc082WsQ