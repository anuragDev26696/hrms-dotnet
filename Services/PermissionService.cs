using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.Mappings;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Models.Responses;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Services;

public class PermissionService : IPermissionService
{
    private readonly AppDbContext _context;
    public PermissionService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ApiResponse<PermissionResponseDto>> CreateAsync(PermissionCreateDto dto)
    {
        var resource = dto.Resource.Trim();
        var action = dto.Action.Trim();
        var name = $"{resource}.{action}";

        if (string.IsNullOrWhiteSpace(resource) || string.IsNullOrWhiteSpace(action))
        {
            return ApiResponse<PermissionResponseDto>.Error("Resource and action is required.", statusCode: 400);
        }

        var exists = await _context.Permissions.AnyAsync(x => x.Action == action && x.Resource == resource );

        if (exists)
        {
            return ApiResponse<PermissionResponseDto>.Error("Permission already exists.", statusCode: 409);
        }

        var permission = new Permission
        {
            Action = action,
            Resource = resource,
            Name = name,
            Description = dto.Description,
            IsBasic = true,
            IsSystem = false,
        };

        _context.Permissions.Add(permission);
        await _context.SaveChangesAsync();

        var response = permission.PermissionResponse();
        return ApiResponse<PermissionResponseDto>.Success(response, "Permission created successfully.", statusCode: 201);
    }

    public async Task<ApiResponse<List<PermissionResponseDto>>> GetAllAsync()
    {
        var permissions = await _context.Permissions
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => x.PermissionResponse())
            .ToListAsync();

        return ApiResponse<List<PermissionResponseDto>>.Success(permissions, "Permissions retrieved successfully.", statusCode: 200);
    }

    // public async Task<ApiResponse<PermissionResponseDto>> UpdateAsync(int id, PermissionCreateDto dto)
    // {
    //     var name = dto.Name.Trim();
    //     if (string.IsNullOrWhiteSpace(name))
    //     {
    //         return ApiResponse<PermissionResponseDto>.Error("Permission name is required.", statusCode: 400);
    //     }

    //     var permission = await _context.Permissions.FirstOrDefaultAsync(x => x.Id == id);
    //     if (permission is null)
    //     {
    //         return ApiResponse<PermissionResponseDto>.Error("Permission not found.", statusCode: 404);
    //     }

    //     var duplicate = await _context.Permissions.AnyAsync(x => x.Id != id && x.Name == name);
    //     if (duplicate)
    //     {
    //         return ApiResponse<PermissionResponseDto>.Error("Permission already exists.", statusCode: 409);
    //     }

    //     permission.Name = name;
    //     await _context.SaveChangesAsync();

    //     var response = new PermissionResponseDto
    //     {
    //         Id = permission.Id,
    //         Name = permission.Name
    //     };

    //     return ApiResponse<PermissionResponseDto>.Success(response, "Permission updated successfully.", statusCode: 200);
    // }

    public async Task<ApiResponse<int?>> DeleteAsync(int id)
    {
        var permission = await _context.Permissions.FirstOrDefaultAsync(x => x.Id == id);
        if (permission is null)
        {
            return ApiResponse<int?>.Error("Permission not found.", statusCode: 404);
        }

        var isAssigned = await _context.RolePermissions.AnyAsync(x => x.PermissionId == id);
        if (isAssigned)
        {
            return ApiResponse<int?>.Error("Permission is assigned to one or more roles. Remove the permission from all roles before deleting it.", statusCode: 409);
        }

        _context.Permissions.Remove(permission);
        await _context.SaveChangesAsync();

        return ApiResponse<int?>.Success(id, "Permission deleted successfully.", statusCode: 200);
    }
}