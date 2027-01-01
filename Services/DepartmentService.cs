using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.DTOs.Department;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Models.Responses;
using EmployeeManagement.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Services;

public class DepartmentService : IDepartmentService
{
    private readonly AppDbContext _context;
    private readonly IBusinessTimeService _businessTime;

    public DepartmentService(AppDbContext context, IBusinessTimeService businessTime)
    {
        _context = context;
        _businessTime = businessTime;
    }

    public async Task<ApiResponse<PagedResponseDto<DepartmentResponseDto>>> GetAllAsync(DepartmentSearchDTO dto)
    {
        var pageNumber = dto.PageNumber ?? 1;
        var pageSize = dto.PageSize ?? 10;
        var isInvalidPagination  = pageNumber < 1 || pageSize < 1 || pageSize > 100;
        var invalidPageMessage = pageNumber < 1 ? "Page number must be greater than or equal to 1." : "Page size must be between 1 and 100.";

        if (isInvalidPagination)
        {
            return ApiResponse<PagedResponseDto<DepartmentResponseDto>>.Error(invalidPageMessage);
        }

        var query = _context.Departments.AsNoTracking().Include(d => d.ParentDepartment).AsQueryable();
        if (dto.IsDeleted.HasValue)
        {
            query = query.Where(d => d.IsDeleted == dto.IsDeleted.Value);
        }
        if (!string.IsNullOrWhiteSpace(dto.Keyword))
        {
            var keyword = dto.Keyword.Trim().ToLower();
            query = query.Where(d => EF.Functions.ILike(d.Name, $"%{keyword}%"));
        }
        if (dto.IsActive.HasValue)
        {
            query = query.Where(d => d.IsActive == dto.IsActive.Value);
        }

        var totalRecords = await query.CountAsync();
        var departments = await query.OrderBy(d => d.Name).ThenBy(d => d.Id).Skip((pageNumber - 1) * pageSize).Take(pageSize).Select(d => d.ToResponseDto()).ToListAsync();
        var totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);
        var response = new PagedResponseDto<DepartmentResponseDto>
        {
            Items = departments,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalRecords = totalRecords,
            TotalPages = totalPages
        };

        return ApiResponse<PagedResponseDto<DepartmentResponseDto>>.Success(response, "Departments fetched successfully.");
    }

    public async Task<ApiResponse<DepartmentResponseDto>> GetByIdAsync(int id)
    {
        var department = await _context.Departments
            .AsNoTracking()
            .Where(d => d.Id == id && !d.IsDeleted)
            .Select(d => d.ToResponseDto())
            .FirstOrDefaultAsync();

        if (department is null)
        {
            return ApiResponse<DepartmentResponseDto>.Error("Department not found.");
        }

        return ApiResponse<DepartmentResponseDto>.Success(department, "Department fetched successfully.");
    }

    public async Task<ApiResponse<DepartmentResponseDto>> CreateAsync(CreateDepartmentDto dto)
    {
        var name = dto.Name.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            return ApiResponse<DepartmentResponseDto>.Error("Department name is required.");
        }

        Department? parentDepartment = null;

        if (dto.ParentDepartmentId.HasValue)
        {
            parentDepartment = await _context.Departments.FirstOrDefaultAsync(d => d.Id == dto.ParentDepartmentId.Value && !d.IsDeleted);

            if (parentDepartment is null)
            {
                return ApiResponse<DepartmentResponseDto>.Error("Parent department not found.");
            }
            if(parentDepartment != null && parentDepartment.ParentDepartmentId == dto.ParentDepartmentId)
            {
                return ApiResponse<DepartmentResponseDto>.Error("A department cannot be its own grandparent.");
            }
            if(parentDepartment != null && parentDepartment.ParentDepartmentId.HasValue)
            {
                return ApiResponse<DepartmentResponseDto>.Error("A subdepartment cannot be assigned as a parent department.");
            }
        }
        
        var existName = await _context.Departments.AnyAsync(d => d.Name == name && !d.IsDeleted);
        if(existName)
        {
            return ApiResponse<DepartmentResponseDto>.Error("A department/sup-department is already exist with this name.");
        }

        var department = new Department
        {
            Name = name,
            ParentDepartmentId = dto.ParentDepartmentId,
            IsActive = dto.IsActive,
        };

        _context.Departments.Add(department);
        await _context.SaveChangesAsync();
        var response = department.ToResponseDto();
        return ApiResponse<DepartmentResponseDto>.Success(response, "Department created successfully.", 201);
    }

    public async Task<ApiResponse<DepartmentResponseDto>> UpdateAsync(int id, CreateDepartmentDto dto)
    {
        var department = await _context.Departments.FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted);
        if (department is null)
        {
            return ApiResponse<DepartmentResponseDto>.Error("Department not found.");
        }

        var name = dto.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            return ApiResponse<DepartmentResponseDto>.Error("Department name is required.");
        }

        var existName = await _context.Departments.FirstOrDefaultAsync(d => d.Name == name && d.Id != id && !d.IsDeleted);
        if(existName != null)
        {
            return ApiResponse<DepartmentResponseDto>.Error("A department/sup-department is already exist with this name.");
        }

        if (dto.ParentDepartmentId == id)
        {
            return ApiResponse<DepartmentResponseDto>.Error("A department cannot be its own parent.");
        }

        Department? parentDepartment = null;
        if (dto.ParentDepartmentId.HasValue)
        {
            var parentId = dto.ParentDepartmentId.Value;
            parentDepartment = await _context.Departments.FirstOrDefaultAsync(d => d.Id == parentId && !d.IsDeleted);
            if (parentDepartment is null)
            {
                return ApiResponse<DepartmentResponseDto>.Error("Parent department not found.");
            }
            if(parentDepartment != null && parentDepartment.ParentDepartmentId.HasValue)
            {
                return ApiResponse<DepartmentResponseDto>.Error("A subdepartment cannot be assigned as a parent department.");
            }

            var isDescendant = await IsDescendantAsync(dto.ParentDepartmentId.Value, id);
            if (isDescendant)
            {
                return ApiResponse<DepartmentResponseDto>.Error("A department cannot be moved under one of its child departments.");
            }

            var hasChildren = await _context.Departments.AnyAsync(d => d.ParentDepartmentId == id && !d.IsDeleted);
            if (hasChildren)
            {
                return ApiResponse<DepartmentResponseDto>.Error("A department with subdepartments cannot become a subdepartment.");
            }
        }

        var exists = await _context.Departments.AnyAsync(d => d.Id != id && d.Name.ToLower() == name.ToLower() && !d.IsDeleted);
        if (exists)
        {
            return ApiResponse<DepartmentResponseDto>.Error("Department already exists under this parent department.");
        }

        department.Name = name;
        department.ParentDepartmentId = dto.ParentDepartmentId;
        department.IsActive = dto.IsActive;

        await _context.SaveChangesAsync();

        var response = department.ToResponseDto();

        return ApiResponse<DepartmentResponseDto>.Success(response, "Department updated successfully.");
    }

    public async Task<ApiResponse<int?>> DeleteAsync(int id)
    {
        var department = await _context.Departments.FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted);
        if (department is null)
        {
            return ApiResponse<int?>.Error("Department not found.");
        }
        var hasChildren = await _context.Departments.AnyAsync(d => d.ParentDepartmentId == id && !d.IsDeleted);
        if (hasChildren)
        {
            return ApiResponse<int?>.Error("Department cannot be deleted because it has child departments.", statusCode: 400);
        }
        var hasEmployees = await _context.EmployeeDepartments.AnyAsync(ed => (ed.DepartmentId == id || ed.SubDepartmentId == id) && !ed.Employee.IsDeleted);
        if (hasEmployees)
        {
            return ApiResponse<int?>.Error("Department cannot be deleted because employees are assigned to it.", statusCode: 400);
        }

        department.IsDeleted = true;
        department.DeletedAt = _businessTime.UtcNow;
        await _context.SaveChangesAsync();
        return ApiResponse<int?>.Success(id, "Department deleted successfully.");
    }

    private async Task<bool> IsDescendantAsync(int departmentId, int ancestorId)
    {
        var currentParentId = await _context.Departments
            .Where(d => d.Id == departmentId)
            .Select(d => d.ParentDepartmentId)
            .FirstOrDefaultAsync();

        while (currentParentId.HasValue)
        {
            if (currentParentId.Value == ancestorId)
            {
                return true;
            }

            currentParentId = await _context.Departments
                .Where(d => d.Id == currentParentId.Value)
                .Select(d => d.ParentDepartmentId)
                .FirstOrDefaultAsync();
        }

        return false;
    }

    public async Task<ApiResponse<int?>> RestoreAsync(int id)
    {
        var department = await _context.Departments.FirstOrDefaultAsync(d => d.Id == id && d.IsDeleted);
        if (department is null)
        {
            return ApiResponse<int?>.Error("Department not found or not deleted.");
        }

        var duplicateExists = await _context.Departments.AnyAsync(d => !d.IsDeleted && d.Id != department.Id && d.Name.ToLower() == department.Name.ToLower());
        if (duplicateExists)
        {
            return ApiResponse<int?>.Error("Cannot restore department because an active department with the same name already exists under the same parent.", statusCode: 409);
        }

        if (department.ParentDepartmentId.HasValue)
        {
            var parentExists = await _context.Departments.AnyAsync(d => d.Id == department.ParentDepartmentId.Value && !d.IsDeleted);

            if (!parentExists)
            {
                return ApiResponse<int?>.Error("Cannot restore department because its parent department is deleted or unavailable.", statusCode: 409);
            }
        }
        department.IsDeleted = false;
        department.DeletedAt = null;
        await _context.SaveChangesAsync();
        return ApiResponse<int?>.Success(id, "Department restored successfully.");
    }
}