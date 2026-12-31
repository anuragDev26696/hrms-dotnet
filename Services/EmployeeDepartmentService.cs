using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.DTOs.Employee;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Models.Responses;
using EmployeeManagement.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Services;

public class EmployeeDepartmentService : IEmployeeDepartmentService
{
    private readonly AppDbContext _context;
    public EmployeeDepartmentService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ApiResponse<List<EmployeeDepartmentResponseDto>>> GetByEmployeeIdAsync(int employeeId)
    {
        var employeeExists = await _context.Employees.AnyAsync(x => x.Id == employeeId);

        if (!employeeExists)
        {
            return ApiResponse<List<EmployeeDepartmentResponseDto>>.Error("Employee not found.");
        }

        var assignments = await _context.EmployeeDepartments
            .AsNoTracking()
            .Where(x => x.EmployeeId == employeeId)
            .Select(x => new EmployeeDepartmentResponseDto
            {
                Id = x.Id,
                DepartmentId = x.DepartmentId,
                DepartmentName = x.Department.Name,
                SubDepartmentId = x.SubDepartmentId,
                SubDepartmentName = x.SubDepartment != null
                    ? x.SubDepartment.Name
                    : null,
                IsPrimary = x.IsPrimary,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync();

        return ApiResponse<List<EmployeeDepartmentResponseDto>>.Success(assignments, "Employee departments fetched successfully.");
    }

    public async Task<ApiResponse<EmployeeDepartmentResponseDto>> AddAsync(int employeeId, EmployeeDepartmentDto dto)
    {
        var employeeExists = await _context.Employees.AnyAsync(x => x.Id == employeeId);

        if (!employeeExists)
        {
            return ApiResponse<EmployeeDepartmentResponseDto>.Error("Employee not found.");
        }

        var validationResult = await ValidateDepartmentAssignmentAsync(dto);

        if (validationResult is not null)
        {
            return ApiResponse<EmployeeDepartmentResponseDto>.Error(validationResult);
        }

        var duplicateExists = await _context.EmployeeDepartments
            .AnyAsync(x =>
                x.EmployeeId == employeeId &&
                x.DepartmentId == dto.DepartmentId &&
                x.SubDepartmentId == dto.SubDepartmentId);

        if (duplicateExists)
        {
            return ApiResponse<EmployeeDepartmentResponseDto>.Error("This department assignment already exists.");
        }

        var assignment = new EmployeeDepartment
        {
            EmployeeId = employeeId,
            DepartmentId = dto.DepartmentId,
            SubDepartmentId = dto.SubDepartmentId,
            IsPrimary = dto.IsPrimary
        };

        if (dto.IsPrimary)
        {
            await ClearPrimaryAsync(employeeId);
        }

        _context.EmployeeDepartments.Add(assignment);
        await _context.SaveChangesAsync();
        return await GetAssignmentResponseAsync(assignment.Id, "Department assigned successfully.");
    }

    public async Task<ApiResponse<bool>> RemoveAsync(int employeeId, int employeeDepartmentId)
    {
        var assignment = await _context.EmployeeDepartments
            .FirstOrDefaultAsync(x => x.Id == employeeDepartmentId && x.EmployeeId == employeeId);

        if (assignment is null)
        {
            return ApiResponse<bool>.Error("Employee department assignment not found.");
        }

        var assignmentCount = await _context.EmployeeDepartments.CountAsync(x => x.EmployeeId == employeeId);

        if (assignmentCount == 1)
        {
            return ApiResponse<bool>.Error("Employee must have at least one department.");
        }

        if (assignment.IsPrimary)
        {
            return ApiResponse<bool>.Error("Primary department cannot be removed. Set another department as primary first.");
        }

        _context.EmployeeDepartments.Remove(assignment);

        await _context.SaveChangesAsync();

        return ApiResponse<bool>.Success(true,"Department assignment removed successfully.");
    }

    public async Task<ApiResponse<EmployeeDepartmentResponseDto>> SetPrimaryAsync(int employeeId, int employeeDepartmentId)
    {
        var assignment = await _context.EmployeeDepartments.FirstOrDefaultAsync(x => x.Id == employeeDepartmentId && x.EmployeeId == employeeId);

        if (assignment is null)
        {
            return ApiResponse<EmployeeDepartmentResponseDto>.Error("Employee department assignment not found.");
        }

        await ClearPrimaryAsync(employeeId);

        assignment.IsPrimary = true;

        await _context.SaveChangesAsync();

        return await GetAssignmentResponseAsync(assignment.Id, "Primary department updated successfully.");
    }

    private async Task<string?> ValidateDepartmentAssignmentAsync(EmployeeDepartmentDto dto)
    {
        var department = await _context.Departments.FirstOrDefaultAsync(x => x.Id == dto.DepartmentId);

        if (department is null)
        {
            return "Department not found.";
        }

        if (dto.SubDepartmentId.HasValue)
        {
            var subDepartment = await _context.Departments
                .FirstOrDefaultAsync(x =>
                    x.Id == dto.SubDepartmentId.Value);

            if (subDepartment is null)
            {
                return "Sub-department not found.";
            }

            if (subDepartment.ParentDepartmentId != dto.DepartmentId)
            {
                return "Sub-department does not belong to the selected department.";
            }
        }
        else
        {
            var hasChildren = await _context.Departments.AnyAsync(x => x.ParentDepartmentId == dto.DepartmentId);

            if (hasChildren)
            {
                return "A sub-department is required for this department.";
            }
        }

        return null;
    }

    private async Task ClearPrimaryAsync(int employeeId)
    {
        await _context.EmployeeDepartments
            .Where(x => x.EmployeeId == employeeId && x.IsPrimary)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.IsPrimary, false));
    }

    private async Task<ApiResponse<EmployeeDepartmentResponseDto>> GetAssignmentResponseAsync(int assignmentId, string message)
    {
        var response = await _context.EmployeeDepartments
            .AsNoTracking()
            .Where(x => x.Id == assignmentId)
            .Select(x => new EmployeeDepartmentResponseDto
            {
                Id = x.Id,
                DepartmentId = x.DepartmentId,
                DepartmentName = x.Department.Name,
                SubDepartmentId = x.SubDepartmentId,
                SubDepartmentName = x.SubDepartment != null
                    ? x.SubDepartment.Name
                    : null,
                IsPrimary = x.IsPrimary,
                CreatedAt = x.CreatedAt
            })
            .FirstAsync();

        return ApiResponse<EmployeeDepartmentResponseDto>.Success(response, message);
    }
}