using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.DTOs.Auth;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Models.Responses;
using EmployeeManagement.Api.Services.Interface;
using EmployeeManagement.Api.Mappings;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using EmployeeManagement.Api.Services;
using EmployeeManagement.Api.DTOs;

public class AuthService : IAuthService
{
    private readonly AppDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly JwtSettings _jwtOptions;
    private readonly IEmployeeService _employeeService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        AppDbContext context,
        IPasswordHasher<User> passwordHasher,
        IOptions<JwtSettings> jwtSettings,
        IHttpContextAccessor httpContextAccessor,
        IEmployeeService employeeService,
        ILogger<AuthService> logger)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _jwtOptions = jwtSettings.Value;
        _employeeService = employeeService;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    private int CurrentUserId {
        get {
            var userIdClaim = _httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(userIdClaim, out var userId) ? userId : 0;
        }
    }

    public async Task<ApiResponse<LoginResponseDto>> LoginAsync(LoginRequestDto request)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var user = await _context.Users
            .Include(x => x.PrimaryRole)
            .Include(x => x.UserRoles)
                .ThenInclude(x => x.Role)
                    .ThenInclude(x => x.RolePermissions)
                        .ThenInclude(x => x.Permission)
            .FirstOrDefaultAsync(x => x.Email == email);

        if (user is null)
        {
            return ApiResponse<LoginResponseDto>.Error("Invalid email or password.");
        }

        var passwordVerificationResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

        if (passwordVerificationResult == PasswordVerificationResult.Failed)
        {
            return ApiResponse<LoginResponseDto>.Error("Invalid email or password.");
        }
        
        if (!user.IsActive)
        {
            return ApiResponse<LoginResponseDto>.Error("Your account is inactive. Please contact your administrator.", statusCode: 401);
        }

        var employee = await _context.Employees.FirstOrDefaultAsync(x => x.UserId == user.Id);
        if (employee is not null)
        {
            if(!employee.IsActive || employee.IsDeleted)
            {
                string msg = !employee.IsActive ? "Your employee account is inactive." : employee.IsDeleted ? "Your employee account has been deleted." : "Your employee account has an unknown issue.";
                return ApiResponse<LoginResponseDto>.Error($"{msg} Please contact your administrator.");
            }
        }

        if (user.PrimaryRole is null)
        {
            return ApiResponse<LoginResponseDto>.Error("User primary role is not configured.", statusCode: 500);
        }

        if (!user.UserRoles.Any(x => x.RoleId == user.PrimaryRoleId))
        {
            return ApiResponse<LoginResponseDto>.Error("User primary role is not assigned to the user.", statusCode: 500);
        }

        var sessionId = Guid.NewGuid();
        var expiresAt = DateTime.UtcNow.AddMinutes(_jwtOptions.ExpiresInMinutes);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.Name),
            new("sid", sessionId.ToString())
        };

        var roles = user.UserRoles.Select(x => x.Role.Id).Distinct();

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role.ToString()));
        }

        var permissions = user.UserRoles
            .SelectMany(x => x.Role.RolePermissions)
            .Select(x => x.Permission.Name)
            .Distinct();

        foreach (var permission in permissions)
        {
            claims.Add(new Claim("permission", permission));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds
        );

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);
        var refreshToken = GenerateRefreshToken();
        var refreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            SessionId = sessionId,
            TokenHash = HashRefreshToken(refreshToken),
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            DeviceName = string.IsNullOrWhiteSpace(request.DeviceName) ? null : request.DeviceName.Trim(),
            UserAgent = _httpContextAccessor.HttpContext?.Request.Headers.UserAgent.ToString(),
            IpAddress = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString(),
            LastUsedAt = DateTime.UtcNow
        };

        _context.RefreshTokens.Add(refreshTokenEntity);
        await _context.SaveChangesAsync();
        var response = new LoginResponseDto
        {
            AccessToken = tokenString,
            RefreshToken = refreshToken,
            ExpiresAt = expiresAt,
            User = user.LoginUserResponse()
        };

        return ApiResponse<LoginResponseDto>.Success(response, "Login successful.");
    }

    private static string GenerateRefreshToken()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(randomBytes);
    }

    private static string HashRefreshToken(string token)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(hash);
    }

    
    public async Task<ApiResponse<LoginResponseDto>> RefreshTokenAsync(RefreshTokenRequestDto request)
    {
        var tokenHash = HashRefreshToken(request.RefreshToken);
        var refreshToken = await _context.RefreshTokens.Include(x => x.User).ThenInclude(x => x.PrimaryRole)
            .Include(x => x.User)
                .ThenInclude(x => x.UserRoles)
                    .ThenInclude(x => x.Role)
                        .ThenInclude(x => x.RolePermissions)
                            .ThenInclude(x => x.Permission)
            .FirstOrDefaultAsync(x => x.TokenHash == tokenHash);

        if (refreshToken is null)
        {
            return ApiResponse<LoginResponseDto>.Error("Invalid refresh token.", statusCode: 401);
        }

        if (!refreshToken.User.IsActive)
        {
            return ApiResponse<LoginResponseDto>.Error("Your account is inactive. Please contact your administrator.", statusCode: 401);
        }

        var employee = await _context.Employees.FirstOrDefaultAsync(x => x.UserId == refreshToken.UserId);
        if (employee is not null)
        {
            string msg = !employee.IsActive ? "Your employee account is inactive." : employee.IsDeleted ? "Your employee account has been deleted." : "Your employee account has an unknown issue.";
            if(!employee.IsActive || employee.IsDeleted)
            {
                return ApiResponse<LoginResponseDto>.Error($"{msg} Please contact your administrator.", statusCode: 401);
            }
        }

        var now = DateTime.UtcNow;
        if (refreshToken.RevokedAt.HasValue)
        {
            await _context.RefreshTokens.Where(x => x.SessionId == refreshToken.SessionId && x.RevokedAt == null && x.ExpiresAt > now).ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RevokedAt, now));
            
            return ApiResponse<LoginResponseDto>.Error("Refresh token reuse detected. This session has been revoked. Please log in again.", statusCode: 401);
        }

        if (refreshToken.ExpiresAt <= now)
        {
            return ApiResponse<LoginResponseDto>.Error("Refresh token has expired.", statusCode: 401);
        }

        var user = refreshToken.User;
        if (user.PrimaryRole is null)
        {
            return ApiResponse<LoginResponseDto>.Error("User primary role is not configured.", statusCode: 500);
        }

        if (!user.UserRoles.Any(x => x.RoleId == user.PrimaryRoleId))
        {
            return ApiResponse<LoginResponseDto>.Error("User primary role is not assigned to the user.", statusCode: 500);
        }

        var expiresAt = now.AddMinutes(_jwtOptions.ExpiresInMinutes);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.Name),
            new("sid", refreshToken.SessionId.ToString())
        };

        var roles = user.UserRoles.Select(x => x.Role.Name).Distinct();
        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var permissions = user.UserRoles
            .SelectMany(x => x.Role.RolePermissions)
            .Select(x => x.Permission.Name)
            .Distinct();

        foreach (var permission in permissions)
        {
            claims.Add(new Claim("permission", permission));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var jwt = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        var accessToken = new JwtSecurityTokenHandler().WriteToken(jwt);
        var newRefreshToken = GenerateRefreshToken();
        var response = new LoginResponseDto
        {
            AccessToken = accessToken,
            ExpiresAt = expiresAt,
            RefreshToken = newRefreshToken,
            User = user.LoginUserResponse()
        };

        // Atomically revoke the old token and create its replacement.
        await using var transaction = await _context.Database.BeginTransactionAsync();
        var updatedRows = await _context.RefreshTokens
            .Where(x =>
                x.Id == refreshToken.Id &&
                x.RevokedAt == null &&
                x.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.RevokedAt, now)
                .SetProperty(x => x.LastUsedAt, now));

        if (updatedRows == 0)
        {
            await transaction.RollbackAsync();
            return ApiResponse<LoginResponseDto>.Error("Refresh token has already been used, revoked, or expired.", statusCode: 401);
        }

        var newRefreshTokenEntity = new RefreshToken
        {
            UserId = refreshToken.UserId,
            SessionId = refreshToken.SessionId,
            TokenHash = HashRefreshToken(newRefreshToken),
            CreatedAt = now,
            ExpiresAt = now.AddDays(7),
            DeviceName = string.IsNullOrWhiteSpace(request.DeviceName) ? refreshToken.DeviceName : request.DeviceName.Trim(),
            UserAgent = _httpContextAccessor.HttpContext?.Request.Headers.UserAgent.ToString(),
            IpAddress = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString(),
            LastUsedAt = null
        };

        _context.RefreshTokens.Add(newRefreshTokenEntity);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return ApiResponse<LoginResponseDto>.Success(response, "Token refreshed successfully.");
    }

    public async Task<ApiResponse<bool?>> LogoutAsync(RefreshTokenRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return ApiResponse<bool?>.Error("Refresh token is required.", statusCode: 400);
        }
        var tokenHash = HashRefreshToken(request.RefreshToken);
        var refreshToken = await _context.RefreshTokens.AsNoTracking().FirstOrDefaultAsync(x => x.TokenHash == tokenHash);
        if (refreshToken is null)
        {
            return ApiResponse<bool?>.Error("Invalid refresh token.", statusCode: 401);
        }

        var now = DateTime.UtcNow;
        var revokedRows = await _context.RefreshTokens.Where(x => x.SessionId == refreshToken.SessionId && x.UserId == refreshToken.UserId && x.RevokedAt == null && x.ExpiresAt > now).ExecuteUpdateAsync(x => x.SetProperty(r => r.RevokedAt, now));

        var msg = revokedRows > 0 ? "Logout successful." : "Session is already logged out or expired.";
        return ApiResponse<bool?>.Success(true, msg);
    }

    public async Task<ApiResponse<object?>> ChangePasswordAsync(int userId, ChangePasswordDto dto)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null)
        {
            return ApiResponse<object?>.Error("User not found.", statusCode: 404);
        }

        var passwordResult = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            dto.CurrentPassword);

        if (passwordResult == PasswordVerificationResult.Failed)
        {
            return ApiResponse<object?>.Error("Current password is incorrect.");
        }

        if (dto.CurrentPassword == dto.NewPassword)
        {
            return ApiResponse<object?>.Error("New password must be different from the current password.");
        }

        if (dto.NewPassword.Length < 8)
        {
            return ApiResponse<object?>.Error("New password must be at least 8 characters long.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, dto.NewPassword);
            user.UpdatedAt = DateTime.UtcNow;

            var refreshTokens = await _context.RefreshTokens
                .Where(x => x.UserId == userId && x.RevokedAt == null)
                .ToListAsync();

            foreach (var refreshToken in refreshTokens)
            {
                refreshToken.RevokedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return ApiResponse<object?>.Success(null, "Password changed successfully.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<ApiResponse<object?>> ForgotPasswordAsync(ForgotPasswordDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email);

        if (user is null)
        {
            return ApiResponse<object?>.Error("If an account exists with this email, a password reset link will be sent.", statusCode: 404);
        }

        var existingResetTokens = await _context.PasswordResetTokens
            .Where(x =>
                x.UserId == user.Id &&
                x.UsedAt == null &&
                x.ExpiresAt > DateTime.UtcNow)
            .ToListAsync();

        foreach (var existingToken in existingResetTokens)
        {
            existingToken.UsedAt = DateTime.UtcNow;
        }

        var tokenBytes = RandomNumberGenerator.GetBytes(64);
        var resetToken = Convert.ToBase64String(tokenBytes);
        var tokenHash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(resetToken)));

        var resetTokenEntity = new PasswordResetToken
        {
            UserId = user.Id,
            TokenHash = tokenHash,
            ExpiresAt = DateTime.UtcNow.AddMinutes(15),
            CreatedAt = DateTime.UtcNow
        };

        _context.PasswordResetTokens.Add(resetTokenEntity);
        await _context.SaveChangesAsync();

        return ApiResponse<object?>.Success(
            new
            {
                Token = resetToken,
                ExpiresAt = resetTokenEntity.ExpiresAt
            },
            "Password reset token generated successfully.");
    }

    public async Task<ApiResponse<object?>> ResetPasswordAsync(ResetPasswordDto dto)
    {
        var tokenHash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(dto.Token)));

        var resetToken = await _context.PasswordResetTokens
            .FirstOrDefaultAsync(x => x.TokenHash == tokenHash && x.UsedAt == null);

        if (resetToken is null)
        {
            return ApiResponse<object?>.Error("Invalid or already used reset token.");
        }

        if (resetToken.ExpiresAt <= DateTime.UtcNow)
        {
            return ApiResponse<object?>.Error("Password reset token has expired.");
        }

        var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == resetToken.UserId);
        if (user is null)
        {
            return ApiResponse<object?>.Error("User not found.", statusCode: 404);
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, dto.NewPassword);
            user.UpdatedAt = DateTime.UtcNow;
            resetToken.UsedAt = DateTime.UtcNow;

            var refreshTokens = await _context.RefreshTokens
                .Where(x =>
                    x.UserId == user.Id &&
                    x.RevokedAt == null)
                .ToListAsync();

            foreach (var refreshToken in refreshTokens)
            {
                refreshToken.RevokedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return ApiResponse<object?>.Success(null, "Password reset successfully.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<ApiResponse<List<string>>> GetMyPermissionsAsync(int userId)
    {
        var userExists = await _context.Users.AnyAsync(u => u.Id == userId);
        if (!userExists)
        {
            return ApiResponse<List<string>>.Error("User not found.", statusCode: 404);
        }

        var permissions = await _context.UserRoles
            .Where(ur => ur.UserId == userId)
            .SelectMany(ur => ur.Role.RolePermissions)
            .Select(rp => rp.Permission.Name)
            .Distinct()
            .OrderBy(permission => permission)
            .ToListAsync();

        return ApiResponse<List<string>>.Success(permissions, "User permissions retrieved successfully.");
    }

    public async Task<ApiResponse<object?>> GetCurrentUserAsync(int userId, string role)
    {
        if (role == "1")
        {
            var user = await _context.Users.AsNoTracking().Include(u => u.PrimaryRole).Include(u => u.UserRoles).ThenInclude(ur => ur.Role).FirstOrDefaultAsync(u => u.Id == userId);
            if (user is null)
            {
                return ApiResponse<object?>.Error("User not found.", statusCode: 404);
            }

            var userResponse = user.LoginUserResponse();

            return ApiResponse<object?>.Success(userResponse, "User profile retrieved successfully.");
        }

        var employee = await _context.Employees
            .AsNoTracking()
            .Where(e => e.UserId == userId)
            .Select(e => new { e.Id })
            .FirstOrDefaultAsync();

        if (employee is null)
        {
            return ApiResponse<object?>.Error("Employee profile not found.", statusCode: 404);
        }

        var employeeResponse = await _employeeService.GetByIdAsync(employee.Id);

        if (!employeeResponse.IsSuccess)
        {
            return ApiResponse<object?>.Error(employeeResponse.Message, statusCode: employeeResponse.StatusCode);
        }

        return ApiResponse<object?>.Success(employeeResponse.Data, "User profile retrieved successfully.");
    }

    public async Task<ApiResponse<PagedResponseDto<ActiveSessionDto>>> GetAllActiveSessionsAsync(SessionSearchDto req)
    {
        var pageNumber = req.PageNumber ?? 1;
        var pageSize = req.PageSize ?? 10;
        var isInvalidPagination  = pageNumber < 1 || pageSize < 1 || pageSize > 100;
        var invalidPageMessage = pageNumber < 1 ? "Page number must be greater than or equal to 1." : "Page size must be between 1 and 100.";

        if (isInvalidPagination )
        {
            return ApiResponse<PagedResponseDto<ActiveSessionDto>>.Error(invalidPageMessage);
        }

        var currentUserId = CurrentUserId;
        if (currentUserId <= 0)
        {
            return ApiResponse<PagedResponseDto<ActiveSessionDto>>.Error("Current user ID is required.", statusCode: 401);
        }

        var user = _httpContextAccessor.HttpContext?.User;
        var canViewAllSessions = user?.HasClaim("permission", Permissions.UserViewSessions) == true;
        var now = DateTime.UtcNow;
        IQueryable<RefreshToken> query = _context.RefreshTokens.AsNoTracking().Include(x => x.User);
        if(!canViewAllSessions)
        {
            query = query.Where(x => x.UserId == currentUserId);
        }
        else if (req.UserId.HasValue)
        {
            query = query.Where(x => x.UserId == req.UserId.Value);
        }
        var activeTokens = await query.OrderByDescending(x => x.CreatedAt).ToListAsync();
        var sessionQuery = activeTokens.GroupBy(x => new {x.UserId, x.SessionId}).Select(group =>
        {
            var latestToken = group.OrderByDescending(x => x.CreatedAt).First();
            var status = latestToken.RevokedAt != null ? "Revoked" : latestToken.ExpiresAt <= now ? "Expired" : "Active";
            return new {Token = latestToken, Status = status};
        }).ToList();
        var requestStatus = string.IsNullOrWhiteSpace(req.Status) ? "All" : req.Status;
        var validStatus = new[] { "All", "Active", "Revoked", "Expired" };
        if (!validStatus.Contains(requestStatus))
        {
            return ApiResponse<PagedResponseDto<ActiveSessionDto>>.Error("Invalid status. Allowed values are All, Active, Revoked, and Expired.");
        }
        if (requestStatus.Equals("All", StringComparison.OrdinalIgnoreCase) == false)
        {
            sessionQuery = sessionQuery.Where(x => x.Status.Equals(requestStatus, StringComparison.OrdinalIgnoreCase))?.ToList();
        }

        var totalRecords = sessionQuery?.Count;
        var currentSessionId = user?.FindFirst("sid")?.Value;
        var items = sessionQuery?
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new ActiveSessionDto
            {
                Id = x.Token.SessionId,
                UserId = x.Token.UserId,
                UserName = x.Token.User.Name,
                Email = x.Token.User.Email,
                DeviceName = x.Token.DeviceName,
                UserAgent = x.Token.UserAgent,
                IpAddress = x.Token.IpAddress,
                CreatedAt = x.Token.CreatedAt,
                LastUsedAt = x.Token.LastUsedAt,
                ExpiresAt = x.Token.ExpiresAt,
                Status = x.Status,
                IsCurrentSession = currentSessionId != null && x.Token.SessionId.ToString() == currentSessionId
            })
            .ToList();

        var result = new PagedResponseDto<ActiveSessionDto>
        {
            Items = items ?? new List<ActiveSessionDto>(),
            TotalRecords = totalRecords ?? 0,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalPages = (int)Math.Ceiling((totalRecords ?? 0) / (double)pageSize)
        };

        return ApiResponse<PagedResponseDto<ActiveSessionDto>>.Success(result,  "All users' active sessions retrieved successfully.");
    }

    public async Task<ApiResponse<bool>> RevokeSessionAsync(Guid sessionId)
    {
        var currentUserId = CurrentUserId;
        if (currentUserId <= 0)
        {
            return ApiResponse<bool>.Error("Current user ID is required.", statusCode: 401);
        }
        if (sessionId == Guid.Empty)
        {
            return ApiResponse<bool>.Error("A valid session ID is required.");
        }

        var user = _httpContextAccessor.HttpContext?.User;
        var canViewAllSessions = user?.HasClaim("permission", Permissions.UserViewSessions) == true;
        var now = DateTime.UtcNow;
        var query = _context.RefreshTokens.Where(x => x.SessionId == sessionId).Where(x => x.RevokedAt == null && x.ExpiresAt > now);

        if (!canViewAllSessions)
        {
            query = query.Where(x => x.UserId == currentUserId);
        }

        var tokens = await query.ToListAsync();
        if (tokens.Count == 0)
        {
            return ApiResponse<bool>.Error("Active session not found.", statusCode: 404);
        }

        foreach (var token in tokens)
        {
            token.RevokedAt = now;
        }

        await _context.SaveChangesAsync();
        return ApiResponse<bool>.Success(true, "Session revoked successfully.");
    }

    public async Task<bool> IsSessionActiveAsync(string sessionId)
    {
        if (!Guid.TryParse(sessionId, out var sessionGuid))
        {
            return false;
        }

        var now = DateTime.UtcNow;

        return await _context.RefreshTokens.AsNoTracking().AnyAsync(x => x.SessionId == sessionGuid && x.RevokedAt == null && x.ExpiresAt > now);
    }
}