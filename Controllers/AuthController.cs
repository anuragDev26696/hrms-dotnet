using System.Security.Claims;
using EmployeeManagement.Api.Authorization.Policies;
using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.DTOs.Auth;
using EmployeeManagement.Api.Services.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private const string RefreshTokenCookieName = "refreshToken";
    private const string RefreshTokenCookiePath = "/api/auth";
    private readonly IAuthService _authService;
    private readonly IWebHostEnvironment _environment;

    public AuthController(IAuthService authService, IWebHostEnvironment environment)
    {
        _authService = authService;
        _environment = environment;
    }
    
    // [AllowAnonymous]
    // [HttpPost("register")]
    // public async Task<IActionResult> Register([FromBody] RegisterRequestDto request)
    // {
    //     var response = await _authService.RegisterAsync(request);
    //     return StatusCode(response.StatusCode, response);
    // }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
    {
        var response = await _authService.LoginAsync(request);
        if(response.IsSuccess && response.Data is not null)
        {
            SetRefreshTokenCookie(response.Data.RefreshToken);
        }
        return StatusCode(response.StatusCode, response);
    }

    private string GetRefreshTokenCookie()
    {
        return Request.Cookies.TryGetValue(RefreshTokenCookieName, out var refreshToken) ? refreshToken : string.Empty;
    }

    private void SetRefreshTokenCookie(string refreshToken)
    {
        Response.Cookies.Append(
            RefreshTokenCookieName,
            refreshToken,
            GetRefreshTokenCookieOptions()
        );
    }

    private void ClearRefreshTokenCookie()
    {
        Response.Cookies.Delete(RefreshTokenCookieName, GetRefreshTokenCookieOptions());
    }

    private CookieOptions GetRefreshTokenCookieOptions()
    {
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = !_environment.IsDevelopment(),
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddDays(7),
            Path = RefreshTokenCookiePath,
            IsEssential = true
        };
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequestDto request)
    {
        request.RefreshToken = GetRefreshTokenCookie();
        var response = await _authService.LogoutAsync(request);
        ClearRefreshTokenCookie();
        return StatusCode(response.StatusCode, response);
    }

    
    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var role = User.FindFirstValue(ClaimTypes.Role);
        var response = await _authService.GetCurrentUserAsync(int.Parse(id!), role!);
        return StatusCode(response.StatusCode, response);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequestDto request)
    {
        request.RefreshToken = GetRefreshTokenCookie();
        var response = await _authService.RefreshTokenAsync(request);
        if (response.IsSuccess && response.Data is not null)
        {
            SetRefreshTokenCookie(response.Data.RefreshToken);
        }
        else if (response.StatusCode == StatusCodes.Status401Unauthorized)
        {
            ClearRefreshTokenCookie();
        }
        return StatusCode(response.StatusCode, response);
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        var response = await _authService.ChangePasswordAsync(userId, dto);
        return StatusCode(response.StatusCode, response);
    }

    [AllowAnonymous]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto)
    {
        var response = await _authService.ForgotPasswordAsync(dto);
        return StatusCode(response.StatusCode, response);
    }

    [AllowAnonymous]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
    {
        var response = await _authService.ResetPasswordAsync(dto);
        return StatusCode(response.StatusCode, response);
    }

    [Authorize]
    [HttpGet("permissions")]
    public async Task<IActionResult> GetMyPermissions()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }
        var response = await _authService.GetMyPermissionsAsync(userId);
        return StatusCode(response.StatusCode, response);
    }

    [Authorize]
    [HttpPost("sessions/all")]
    public async Task<IActionResult> GetAllActiveSessions([FromBody] SessionSearchDto req)
    {
        var response = await _authService.GetAllActiveSessionsAsync(req);
        return StatusCode(response.StatusCode, response);
    }
    
    [Authorize]
    [HttpPost("sessions/revoke")]
    public async Task<IActionResult> RevokeSession([FromBody] RevokeSessionDto req)
    {
        var response = await _authService.RevokeSessionAsync(req.SessionId);
        return StatusCode(response.StatusCode, response);
    }
}