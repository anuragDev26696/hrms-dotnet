using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.Mappings;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Models.Responses;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Services;

public class RoleService : IRoleService
{
    private readonly AppDbContext _context;
    public RoleService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ApiResponse<List<RoleResponseDto>>> GetAllAsync()
    {
        var roles = await _context.Roles.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new RoleResponseDto
            {
                Id = x.Id,
                Name = x.Name
            })
            .ToListAsync();

        return ApiResponse<List<RoleResponseDto>>.Success(roles, "Roles retrieved successfully.");
    }

    public async Task<ApiResponse<List<PermissionResponseDto>>> GetPermissionsAsync(int roleId)
    {
        var roleExists = await _context.Roles.AnyAsync(x => x.Id == roleId);
        if (!roleExists)
        {
            return ApiResponse<List<PermissionResponseDto>>.Error("Role not found.", statusCode: 404);
        }

        var permissions = await _context.RolePermissions
            .Where(x => x.RoleId == roleId)
            .Select(x => x.Permission)
            .OrderBy(x => x.Name)
            .Select(x => x.PermissionResponse())
            .ToListAsync();

        return ApiResponse<List<PermissionResponseDto>>.Success(permissions, "Role permissions retrieved successfully.");
    }

    public async Task<ApiResponse<int?>> UpdatePermissionsAsync(int roleId, RolePermissionsUpdateDto dto)
    {
        var roleExists = await _context.Roles.AnyAsync(x => x.Id == roleId);
        if (!roleExists)
        {
            return ApiResponse<int?>.Error("Role not found.", statusCode: 404);
        }

        var permissionIds = dto.PermissionIds.Distinct().ToList();
        var existingPermissionIds = await _context.Permissions
            .Where(x => permissionIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync();

        var invalidPermissionIds = permissionIds.Except(existingPermissionIds).ToList();
        if (invalidPermissionIds.Count > 0)
        {
            return ApiResponse<int?>.Error($"Invalid permission ID(s): {string.Join(", ", invalidPermissionIds)}.");
        }

        var existingRolePermissions = await _context.RolePermissions.Where(x => x.RoleId == roleId).ToListAsync();
        _context.RolePermissions.RemoveRange(existingRolePermissions);

        foreach (var permissionId in permissionIds)
        {
            _context.RolePermissions.Add(new RolePermission {
                RoleId = roleId,
                PermissionId = permissionId
            });
        }

        await _context.SaveChangesAsync();

        return ApiResponse<int?>.Success(roleId, "Role permissions updated successfully.");
    }

    public async Task<ApiResponse<List<RoleResponseDto>>> GetRolesAsync(int userId)
    {
        var userExists = await _context.Users.AnyAsync(x => x.Id == userId);

        if (!userExists)
        {
            return ApiResponse<List<RoleResponseDto>>.Error("User not found.", statusCode: 404);
        }

        var roles = await _context.UserRoles
            .Where(x => x.UserId == userId)
            .Select(x => new RoleResponseDto
            {
                Id = x.Role.Id,
                Name = x.Role.Name
            })
            .OrderBy(x => x.Name)
            .ToListAsync();

        return ApiResponse<List<RoleResponseDto>>.Success(roles, "User roles retrieved successfully.");
    }

    public async Task<ApiResponse<object?>> UpdateRolesAsync(int userId, UserRolesUpdateDto dto)
    {
        var userExists = await _context.Users.AnyAsync(x => x.Id == userId);
        if (!userExists)
        {
            return ApiResponse<object?>.Error("User not found.", statusCode: 404);
        }

        var roleIds = dto.RoleIds.Distinct().ToList();

        var existingRoleIds = await _context.Roles
            .Where(x => roleIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync();

        var invalidRoleIds = roleIds.Except(existingRoleIds).ToList();
        if (invalidRoleIds.Count > 0)
        {
            return ApiResponse<object?>.Error($"Invalid role ID(s): {string.Join(", ", invalidRoleIds)}.", statusCode: 400);
        }

        var existingUserRoles = await _context.UserRoles.Where(x => x.UserId == userId).ToListAsync();
        _context.UserRoles.RemoveRange(existingUserRoles);

        foreach (var roleId in roleIds)
        {
            _context.UserRoles.Add(new UserRole
            {
                UserId = userId,
                RoleId = roleId
            });
        }

        await _context.SaveChangesAsync();

        return ApiResponse<object?>.Success(null, "User roles updated successfully.");
    }

}