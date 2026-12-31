using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuditController : ControllerBase
{
    private readonly IAuditLogService _auditService;

    public AuditController(IAuditLogService auditService)
    {
        _auditService = auditService;
    }
    

    [AllowAnonymous]
    [HttpPost("search")]
    public async Task<IActionResult> Search([FromBody] AuditSearchDto request)
    {
        var response = await _auditService.SearchAsync(request);
        return StatusCode(response.StatusCode, response);
    }
}