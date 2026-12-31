using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.DTOs.Auth;
using EmployeeManagement.Api.Models.Responses;

namespace EmployeeManagement.Api.Services.Interface;
public interface IAuthService
{
    // Task<ApiResponse<UserResponseDto>> RegisterAsync(RegisterRequestDto request);
    Task<ApiResponse<LoginResponseDto>> LoginAsync(LoginRequestDto request);
    Task<ApiResponse<LoginResponseDto>> RefreshTokenAsync(RefreshTokenRequestDto request);
    Task<ApiResponse<bool?>> LogoutAsync(RefreshTokenRequestDto request);
    Task<ApiResponse<object?>> ChangePasswordAsync(int userId, ChangePasswordDto dto);
    Task<ApiResponse<object?>> ForgotPasswordAsync(ForgotPasswordDto dto);
    Task<ApiResponse<object?>> ResetPasswordAsync(ResetPasswordDto dto);
    Task<ApiResponse<List<string>>> GetMyPermissionsAsync(int userId);
    Task<ApiResponse<object?>> GetCurrentUserAsync(int userId, string role);
    Task<ApiResponse<bool>> RevokeSessionAsync(Guid sessionId);
    Task<ApiResponse<PagedResponseDto<ActiveSessionDto>>> GetAllActiveSessionsAsync(SessionSearchDto req);
    Task<bool> IsSessionActiveAsync(string sessionId);
}