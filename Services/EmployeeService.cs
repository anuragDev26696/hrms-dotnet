using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Claims;
using ClosedXML.Excel;
using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.DTOs;
using EmployeeManagement.Api.DTOs.Employee;
using EmployeeManagement.Api.Models;
using EmployeeManagement.Api.Models.Responses;
using EmployeeManagement.Api.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Services;

public class EmployeeService : IEmployeeService
{
    private readonly AppDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IAuditLogService _auditLogService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IBusinessTimeService _businessTime;
    public EmployeeService(
        AppDbContext context,
        IPasswordHasher<User> passwordHasher,
        IAuditLogService auditLogService,
        IHttpContextAccessor httpContextAccessor,
        IBusinessTimeService businessTime
    )
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _auditLogService = auditLogService;
        _httpContextAccessor = httpContextAccessor;
        _businessTime = businessTime;
    }

    private int CurrentUserId {
        get {
            var userIdClaim = _httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(userIdClaim, out var userId) ? userId : 0;
        }
    }

    private async Task<bool> EmployeeIdExistsAsync(string employeeId, int? excludeEmployeeId = null)
    {
        var normalizedId = employeeId.Trim().ToLower();

        return await _context.Employees.AnyAsync(e => e.EmployeeId != null && e.EmployeeId.ToLower() == normalizedId && (!excludeEmployeeId.HasValue || e.Id != excludeEmployeeId.Value));
    }

    public async Task<ApiResponse<List<EmployeeResponseDto>>> GetAllAsync()
    {
        var employees = await _context.Employees
            .AsNoTracking()
            .Select(e => new EmployeeResponseDto
            {
                Id = e.Id,
                Name = e.Name,
                Email = e.Email,
                Mobile = e.Mobile,
                Designation = e.Designation,
                PrimaryRoleId = e.PrimaryRoleId,
                PrimaryRoleName = e.PrimaryRole.Name,
                IsDeleted = e.IsDeleted,
                IsActive = e.IsActive,


                Roles = _context.UserRoles.Where(ur => ur.User.Email == e.Email).Select(ur => new EmployeeRoleResponseDto
                    {
                        Id = ur.RoleId,
                        Name = ur.Role.Name,
                        IsPrimary = ur.RoleId == e.PrimaryRoleId
                    })
                    .ToList(),

                CreatedAt = e.CreatedAt,
                UpdatedAt = e.UpdatedAt,

                Departments = e.EmployeeDepartments.Select(ed => new EmployeeDepartmentResponseDto
                    {
                        Id = ed.Id,
                        DepartmentId = ed.DepartmentId,
                        DepartmentName = ed.Department.Name,
                        SubDepartmentId = ed.SubDepartmentId,
                        SubDepartmentName = ed.SubDepartment != null
                            ? ed.SubDepartment.Name
                            : null,
                        IsPrimary = ed.IsPrimary,
                        CreatedAt = ed.CreatedAt
                    })
                    .ToList()
            })
            .ToListAsync();

        return ApiResponse<List<EmployeeResponseDto>>.Success(employees, employees.Count > 0 ? "Employees found." : "Employees not found.");
    }

    public async Task<ApiResponse<EmployeeResponseDto>> GetByIdAsync(int id)
    {
        var employee = await _context.Employees
            .AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new EmployeeResponseDto
            {
                Id = e.Id,
                Name = e.Name,
                Email = e.Email,
                Mobile = e.Mobile,
                PrimaryRoleId = e.PrimaryRoleId,
                PrimaryRoleName = e.PrimaryRole.Name,
                Gender = e.Gender,
                Designation = e.Designation,
                DateOfBirth = e.DateOfBirth,
                JoiningDate = e.JoiningDate,
                EmployeeId = e.EmployeeId,
                ResignationDate = e.ResignationDate,
                IsActive = e.IsActive,

                Roles = _context.UserRoles
                    .Where(ur => ur.User.Email == e.Email)
                    .Select(ur => new EmployeeRoleResponseDto
                    {
                        Id = ur.RoleId,
                        Name = ur.Role.Name,
                        IsPrimary = ur.RoleId == e.PrimaryRoleId
                    })
                    .ToList(),

                CreatedAt = e.CreatedAt,
                UpdatedAt = e.UpdatedAt,

                Departments = e.EmployeeDepartments
                    .Select(ed => new EmployeeDepartmentResponseDto
                    {
                        Id = ed.Id,
                        DepartmentId = ed.DepartmentId,
                        DepartmentName = ed.Department.Name,
                        SubDepartmentId = ed.SubDepartmentId,
                        SubDepartmentName = ed.SubDepartment != null
                            ? ed.SubDepartment.Name
                            : null,
                        IsPrimary = ed.IsPrimary,
                        CreatedAt = ed.CreatedAt
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (employee is null)
        {
            return ApiResponse<EmployeeResponseDto>.Error($"Employee with ID {id} not found.", statusCode: 404);
        }

        return ApiResponse<EmployeeResponseDto>.Success(employee, "Employee fetched successfully.");
    }

    public async Task<ApiResponse<EmployeeResponseDto>> CreateAsync(EmployeeCreateDto dto)
    {
        var currentUserId = CurrentUserId;
        if(currentUserId <= 0)
        {
            return ApiResponse<EmployeeResponseDto>.Error("Current user ID is required.", statusCode: 401);
        }
        if (dto.Departments is null || dto.Departments.Count == 0)
        {
            return ApiResponse<EmployeeResponseDto>.Error("At least one department is required.", statusCode: 409);
        }

        var primaryDepartmentCount = dto.Departments.Count(x => x.IsPrimary);
        if (primaryDepartmentCount != 1)
        {
            return ApiResponse<EmployeeResponseDto>.Error("Exactly one department must be marked as primary.", statusCode: 409);
        }

        if (dto.PrimaryRoleId <= 0)
        {
            return ApiResponse<EmployeeResponseDto>.Error("Primary role is required.", statusCode: 409);
        }

        var roleIds = dto.RoleIds?.Distinct() .ToList() ?? new List<int>();
        if (!roleIds.Contains(dto.PrimaryRoleId))
        {
            roleIds.Insert(0, dto.PrimaryRoleId);
        }

        var roles = await _context.Roles.Where(x => roleIds.Contains(x.Id)).ToListAsync();
        if (roles.Count != roleIds.Count)
        {
            return ApiResponse<EmployeeResponseDto>.Error("One or more selected roles do not exist.", statusCode: 409);
        }

        var email = dto.Email.Trim().ToLowerInvariant();
        var employeeExists = await _context.Employees.AnyAsync(x => x.Email.ToLower() == email);

        if (employeeExists)
        {
            return ApiResponse<EmployeeResponseDto>.Error("Employee with this email already exists.", statusCode: 409);
        }

        var userExists = await _context.Users.AnyAsync(x => x.Email.ToLower() == email);
        if (userExists)
        {
            return ApiResponse<EmployeeResponseDto>.Error("A user with this email already exists.", statusCode: 409);
        }

        if (dto.EmployeeId is not null)
        {
            bool? employeeIdExist = await EmployeeIdExistsAsync(dto.EmployeeId);
            if (employeeIdExist == true)
            {
                return ApiResponse<EmployeeResponseDto>.Error($"Employee ID '{dto.EmployeeId}' already exists.", statusCode: 409);
            }
        }

        var duplicateAssignments = dto.Departments.GroupBy(x => new {
            x.DepartmentId,
            x.SubDepartmentId
        }).Any(x => x.Count() > 1);

        if (duplicateAssignments)
        {
            return ApiResponse<EmployeeResponseDto>.Error("Duplicate department assignments are not allowed.", statusCode: 409);
        }

        foreach (var departmentDto in dto.Departments)
        {
            var validationError = await ValidateDepartmentAssignmentAsync(departmentDto);

            if (validationError is not null)
            {
                return ApiResponse<EmployeeResponseDto>.Error(validationError, statusCode: 409);
            }
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var user = new User
            {
                Name = dto.Name.Trim(),
                Email = email,
                PrimaryRoleId = dto.PrimaryRoleId,
                IsActive = true,
                CreatedAt = _businessTime.UtcNow,
                UpdatedAt = _businessTime.UtcNow
            };

            var defaultPassword = "Welcome@1234";
            user.PasswordHash = _passwordHasher.HashPassword(user, defaultPassword);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var employee = new Employee
            {
                UserId = user.Id,
                Name = dto.Name.Trim(),
                Email = email,
                Mobile = dto.Mobile.Trim(),
                PrimaryRoleId = dto.PrimaryRoleId,
                Gender = dto?.Gender ?? null,
                DateOfBirth = dto?.DateOfBirth ?? null,
                JoiningDate = dto?.JoiningDate ?? null,
                IsActive = dto?.IsActive ?? true,
                EmployeeId = dto?.EmployeeId ?? null,
                ResignationDate = dto?.ResignationDate ?? null,
                Designation = dto?.Designation ?? null,
                CreatedAt = _businessTime.UtcNow,
                UpdatedAt = _businessTime.UtcNow
            };
            _context.Employees.Add(employee);
            await _context.SaveChangesAsync();
            await _auditLogService.LogAsync(
                userId: currentUserId,
                action: "Create",
                entityName: "Employee",
                entityId: employee.Id,
                newValues: new
                {
                    employee.Id,
                    employee.Name,
                    employee.Email,
                    employee.Mobile,
                    employee.UserId,
                    employee.PrimaryRoleId,
                    employee.Gender,
                    employee.DateOfBirth,
                    employee.JoiningDate,
                    employee.IsActive,
                    employee.EmployeeId,
                    employee.ResignationDate,
                    employee.Designation
                }
            );

            foreach (var roleId in roleIds)
            {
                _context.UserRoles.Add(new UserRole {
                    UserId = user.Id,
                    RoleId = roleId
                });
            }

            foreach (var departmentDto in dto!.Departments)
            {
                _context.EmployeeDepartments.Add(
                    new EmployeeDepartment
                    {
                        EmployeeId = employee.Id,
                        DepartmentId = departmentDto.DepartmentId,
                        SubDepartmentId = departmentDto.SubDepartmentId,
                        IsPrimary = departmentDto.IsPrimary,
                        CreatedAt = _businessTime.UtcNow
                    });
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return await GetByIdAsync(employee.Id);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<ApiResponse<EmployeeResponseDto>> UpdateAsync(int id, EmployeeUpdateDto dto)
    {
        var employee = await _context.Employees.FirstOrDefaultAsync(e => e.Id == id);

        if (employee is null)
        {
            return ApiResponse<EmployeeResponseDto>.Error($"Employee with ID {id} not found.", statusCode: 404);
        }
        if (employee.ResignationDate.HasValue && (!dto.ResignationDate.HasValue || dto.IsActive))
        {
            return ApiResponse<EmployeeResponseDto>.Error("A resigned employee cannot be reactivated through the update endpoint.", statusCode: 409);
        }

        var oldValues = new
        {
            employee.Id,
            employee.Name,
            employee.Email,
            employee.Mobile,
            employee.UserId,
            employee.Gender,
            employee.Designation,
            employee.DateOfBirth,
            employee.JoiningDate,
            employee.IsActive,
            employee.EmployeeId,
            employee.ResignationDate
        };
        var currentUserId = CurrentUserId;
        if(currentUserId <= 0)
        {
            return ApiResponse<EmployeeResponseDto>.Error("Current user ID is required.", statusCode: 401);
        }

        if (dto.Departments is null || dto.Departments.Count == 0)
        {
            return ApiResponse<EmployeeResponseDto>.Error("At least one department is required.", statusCode: 409);
        }

        var primaryDepartmentCount = dto.Departments.Count(x => x.IsPrimary);

        if (primaryDepartmentCount != 1)
        {
            return ApiResponse<EmployeeResponseDto>.Error("Exactly one department must be marked as primary.", statusCode: 409);
        }

        var email = dto.Email.Trim().ToLowerInvariant();
        var emailExists = await _context.Employees.AnyAsync(e => e.Id != id && e.Email.ToLower() == email);
        if (emailExists)
        {
            return ApiResponse<EmployeeResponseDto>.Error("Another employee with this email already exists.", statusCode: 409);
        }

        var userExists = await _context.Users.AnyAsync(u => u.Email.ToLower() == email && u.Id != employee.UserId);
        if (userExists)
        {
            return ApiResponse<EmployeeResponseDto>.Error("A user with this email already exists.", statusCode: 409);
        }
        
        if (dto.EmployeeId is not null)
        {
            bool? employeeIdExist = await EmployeeIdExistsAsync(dto.EmployeeId, employee.Id);
            if (employeeIdExist == true)
            {
                return ApiResponse<EmployeeResponseDto>.Error($"Employee ID '{dto.EmployeeId}' already exists.", statusCode: 409);
            }
        }

        var duplicateAssignments = dto.Departments.GroupBy(x => new { x.DepartmentId, x.SubDepartmentId }).Any(x => x.Count() > 1);
        if (duplicateAssignments)
        {
            return ApiResponse<EmployeeResponseDto>.Error("Duplicate department assignments are not allowed.", statusCode: 409);
        }

        foreach (var departmentDto in dto.Departments)
        {
            var validationError = await ValidateDepartmentAssignmentAsync(departmentDto);
            if (validationError is not null)
            {
                return ApiResponse<EmployeeResponseDto>.Error(validationError, statusCode: 409);
            }
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            employee.Name = dto.Name.Trim();
            employee.Email = email;
            employee.Mobile = dto.Mobile.Trim();
            employee.Gender = dto.Gender ?? null;
            employee.DateOfBirth = dto.DateOfBirth ?? null;
            employee.JoiningDate = dto.JoiningDate ?? null;
            employee.EmployeeId = dto.EmployeeId ?? null;
            employee.ResignationDate = dto.ResignationDate ?? null;
            employee.IsActive = dto.IsActive;
            employee.UpdatedAt = _businessTime.UtcNow;
            employee.Designation = dto.Designation;

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == employee.UserId);
            if (user is null)
            {
                return ApiResponse<EmployeeResponseDto>.Error("User account associated with this employee was not found.", statusCode: 409);
            }

            user.Name = dto.Name.Trim();
            user.Email = email;
            user.UpdatedAt = _businessTime.UtcNow;
            user.IsActive = dto.IsActive;

            if (user.IsActive == false)
            {
                var activeRefreshTokens = await _context.RefreshTokens
                    .Where(x => x.UserId == user.Id && x.RevokedAt == null)
                    .ToListAsync();

                foreach (var token in activeRefreshTokens)
                {
                    token.RevokedAt = _businessTime.UtcNow;
                }
            }

            var existingAssignments = await _context.EmployeeDepartments.Where(x => x.EmployeeId == id).ToListAsync();
            _context.EmployeeDepartments.RemoveRange(existingAssignments);

            foreach (var departmentDto in dto.Departments)
            {
                _context.EmployeeDepartments.Add(new EmployeeDepartment {
                    EmployeeId = id,
                    DepartmentId = departmentDto.DepartmentId,
                    SubDepartmentId = departmentDto.SubDepartmentId,
                    IsPrimary = departmentDto.IsPrimary,
                    CreatedAt = _businessTime.UtcNow
                });
            }
            var newValues = new
            {
                employee.Id,
                employee.Name,
                employee.Email,
                employee.Mobile,
                employee.UserId,
                employee.Gender,
                employee.DateOfBirth,
                employee.JoiningDate,
                employee.IsActive,
                employee.EmployeeId,
                employee.ResignationDate,
                employee.Designation
            };
            await _context.SaveChangesAsync();
            await _auditLogService.LogAsync(
                userId: currentUserId,
                action: "Update",
                entityName: "Employee",
                entityId: employee.Id,
                oldValues: oldValues,
                newValues: newValues
            );
            await transaction.CommitAsync();
            var response = await GetByIdAsync(id);
            if(response.IsSuccess)
            {
                response.Message = "Employee updated successfully.";
            }
            return response;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<ApiResponse<int?>> DeleteAsync(int id)
    {
        var currentUserId = CurrentUserId;
        if(currentUserId <= 0)
        {
            return ApiResponse<int?>.Error("Current user ID is required.", statusCode: 401);
        }
        var employee = await _context.Employees.FirstOrDefaultAsync(e => e.Id == id && !e.IsDeleted);
        if (employee is null)
        {
            return ApiResponse<int?>.Error($"Employee with ID {id} not found.", statusCode: 404);
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == employee.UserId);
            var oldValues = new
            {
                employee.IsDeleted,
                employee.DeletedAt,
                employee.UpdatedAt,
                employee.UpdatedBy
            };
            employee.IsDeleted = true;
            employee.DeletedAt = _businessTime.UtcNow;
            employee.UpdatedAt = _businessTime.UtcNow;
            employee.UpdatedBy = currentUserId;

            if (user is not null)
            {
                var activeTokens = await _context.RefreshTokens.Where(t => t.UserId == user.Id && t.RevokedAt == null && t.ExpiresAt > _businessTime.UtcNow).ToListAsync();

                foreach (var token in activeTokens)
                {
                    token.RevokedAt = _businessTime.UtcNow;
                }
            }
            var newvalues = new
            {
                employee.IsDeleted,
                employee.DeletedAt,
                employee.UpdatedAt,
                employee.UpdatedBy
            };

            await _context.SaveChangesAsync();
            await _auditLogService.LogAsync(
                userId: currentUserId,
                action: "Delete",
                entityName: "Employee",
                entityId: employee.Id,
                oldValues: oldValues,
                newValues: newvalues
            );

            await transaction.CommitAsync();
            return ApiResponse<int?>.Success(id, "Employee deleted successfully.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<ApiResponse<PagedResponseDto<EmployeeResponseDto>>> SearchAsync(EmployeeSearchDto dto)
    {
        var pageNumber = dto.PageNumber ?? 1;
        var pageSize = dto.PageSize ?? 10;
        var isInvalidPagination  = pageNumber < 1 || pageSize < 1 || pageSize > 100;
        var invalidPageMessage = pageNumber < 1 ? "Page number must be greater than or equal to 1." : "Page size must be between 1 and 100.";

        if (isInvalidPagination )
        {
            return ApiResponse<PagedResponseDto<EmployeeResponseDto>>.Error(invalidPageMessage);
        }

        var query = _context.Employees.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dto.Keyword))
        {
            var keyword = dto.Keyword.Trim();

            query = query.Where(e => 
                EF.Functions.ILike(e.Name, $"%{keyword}%") ||
                EF.Functions.ILike(e.Email, $"%{keyword}%") ||
                EF.Functions.ILike(e.Mobile, $"%{keyword}%"));
        }
        if (dto.IsDeleted.HasValue && dto.IsDeleted is not null)
        {
            query = query.Where(e => e.IsDeleted == dto.IsDeleted);
        }
        if (dto.RoleIds is { Count: > 0 })
        {
            query = query.Where(e => _context.UserRoles.Any(ur => ur.UserId == e.UserId && dto.RoleIds.Contains(ur.RoleId)));
        }
        if (dto.DepartmentIds is { Count: > 0 })
        {
            query = query.Where(e => _context.EmployeeDepartments.Any(ed => ed.EmployeeId == e.Id && dto.DepartmentIds.Contains(ed.DepartmentId)));
        }
        if (dto.IsActive is not null)
        {
            query = query.Where(e => e.IsActive == dto.IsActive);
        }

        var orderBy = dto.OrderBy?.Trim().ToLower();
        var orderDirection = dto.OrderDirection?.Trim().ToLower();
        var allowedOrderBy = new[] { "id", "name", "email", "createdat", "updatedat" };

        if (!string.IsNullOrWhiteSpace(orderBy) && !allowedOrderBy.Contains(orderBy))
        {
            return ApiResponse<PagedResponseDto<EmployeeResponseDto>>.Error("Invalid orderBy. Allowed values: id, name, email, createdAt, updatedAt.");
        }
        if (!string.IsNullOrWhiteSpace(orderDirection) && orderDirection is not ("asc" or "desc"))
        {
            return ApiResponse<PagedResponseDto<EmployeeResponseDto>>.Error("Order direction must be 'asc' or 'desc'.");
        }

        query = orderBy switch
        {
            "name" => orderDirection == "desc"
                ? query.OrderByDescending(e => e.Name).ThenBy(e => e.Id)
                : query.OrderBy(e => e.Name).ThenBy(e => e.Id),

            "email" => orderDirection == "desc"
                ? query.OrderByDescending(e => e.Email).ThenBy(e => e.Id)
                : query.OrderBy(e => e.Email).ThenBy(e => e.Id),

            "createdat" => orderDirection == "desc"
                ? query.OrderByDescending(e => e.CreatedAt).ThenBy(e => e.Id)
                : query.OrderBy(e => e.CreatedAt).ThenBy(e => e.Id),

            "updatedat" => orderDirection == "desc"
                ? query.OrderByDescending(e => e.UpdatedAt).ThenBy(e => e.Id)
                : query.OrderBy(e => e.UpdatedAt).ThenBy(e => e.Id),

            _ => query.OrderBy(e => e.Id)
        };

        var totalRecords = await query.CountAsync();

        var employeePage = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(EmployeeMapping.ToSearchItemDto())
            .ToListAsync();


        var userIds = employeePage.Select(e => e.UserId).ToList();
        var employeeByUserId = employeePage.ToDictionary(e => e.UserId);
        var userRoles = await _context.UserRoles
            .AsNoTracking()
            .Where(ur => userIds.Contains(ur.UserId))
            .Select(ur => new {
                ur.UserId,
                RoleId = ur.RoleId,
                RoleName = ur.Role.Name
            })
            .ToListAsync();

        var rolesByUserId = userRoles
            .GroupBy(x => x.UserId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(x => new EmployeeRoleResponseDto {
                    Id = x.RoleId,
                    Name = x.RoleName,
                    IsPrimary = employeeByUserId[x.UserId].PrimaryRoleId == x.RoleId
                }).ToList());

        foreach (var employee in employeePage)
        {
            if (rolesByUserId.TryGetValue(employee.UserId, out var roles))
            {
                employee.Employee.Roles = roles;
            }
        }
        var totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);
        var result = new PagedResponseDto<EmployeeResponseDto>
        {
            Items = employeePage.Select(e => e.Employee).ToList(),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalRecords = totalRecords,
            TotalPages = totalPages
        };

        return ApiResponse<PagedResponseDto<EmployeeResponseDto>>.Success(result, "Employees fetched successfully.");
    }

    private async Task<string?> ValidateDepartmentAssignmentAsync(EmployeeDepartmentDto dto)
    {
        var department = await _context.Departments
            .FirstOrDefaultAsync(x => x.Id == dto.DepartmentId);

        if (department is null)
        {
            return $"Department with ID {dto.DepartmentId} not found.";
        }

        if (dto.SubDepartmentId.HasValue)
        {
            var subDepartment = await _context.Departments.FirstOrDefaultAsync(x => x.Id == dto.SubDepartmentId.Value);

            if (subDepartment is null)
            {
                return $"Sub-department with ID {dto.SubDepartmentId.Value} not found.";
            }

            if (subDepartment.ParentDepartmentId != dto.DepartmentId)
            {
                return "Selected sub-department does not belong to the selected department.";
            }
        }
        else
        {
            var hasChildren = await _context.Departments.AnyAsync(x => x.ParentDepartmentId == dto.DepartmentId);

            if (hasChildren)
            {
                return $"Sub-department is required for department '{department.Name}'.";
            }
        }

        return null;
    }

    public async Task<ApiResponse<bool?>> SetAccountStatusAsync(int employeeId, bool isActive)
    {
        var employee = await _context.Employees.FirstOrDefaultAsync(e => e.Id == employeeId && !e.IsDeleted);
        var currentUserId = CurrentUserId;
        if(currentUserId <= 0)
        {
            return ApiResponse<bool?>.Error("Current user ID is required.", statusCode: 401);
        }
        if (employee is null)
        {
            return ApiResponse<bool?>.Error($"Employee with ID {employeeId} not found.", statusCode: 404);
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == employee.UserId);
        if (user is null)
        {
            return ApiResponse<bool?>.Error($"User associated with employee ID {employeeId} not found.", statusCode: 404);
        }

        if (user.IsActive == isActive)
        {
            return ApiResponse<bool?>.Success(true, $"Account is already {(isActive ? "active" : "inactive")}.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var oldEmployeeValues = new
            {
                employee.Id,
                employee.IsActive,
                employee.UpdatedAt
            };
            var oldValues = new
            {
                user.Id,
                user.IsActive,
                user.UpdatedAt
            };

            employee.IsActive = isActive;
            employee.UpdatedAt = _businessTime.UtcNow;
            user.IsActive = isActive;
            user.UpdatedAt = _businessTime.UtcNow;
            var newValues = new
            {
                user.Id,
                user.IsActive,
                user.UpdatedAt
            };

            if (!isActive)
            {
                var activeRefreshTokens = await _context.RefreshTokens.Where(rt => rt.UserId == user.Id && rt.RevokedAt == null).ToListAsync();

                foreach (var token in activeRefreshTokens)
                {
                    token.RevokedAt = _businessTime.UtcNow;
                }
            }

            await _context.SaveChangesAsync();
            await _auditLogService.LogAsync(
                userId: currentUserId,
                action: "Update",
                entityName: "Employee",
                entityId: employee.Id,
                oldValues: oldEmployeeValues,
                newValues: new
                {
                    employee.Id,
                    employee.IsActive,
                    employee.UpdatedAt
                }
            );
            Console.WriteLine($"Old Emp: {oldEmployeeValues.IsActive} \nNew Emp: {employee.IsActive} ");
            await _auditLogService.LogAsync(
                userId: currentUserId,
                action: "Update",
                entityName: "User",
                entityId: user.Id,
                oldValues: oldValues,
                newValues: newValues
            );
            await transaction.CommitAsync();
            return ApiResponse<bool?>.Success(true, $"Employee account {(isActive ? "activated" : "deactivated")} successfully.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<ApiResponse<EmployeeResponseDto>> ResignAsync(int id, EmployeeResignationDto dto)
    {
        var employee = await _context.Employees.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (employee is null)
        {
            return ApiResponse<EmployeeResponseDto>.Error($"Employee with ID {id} not found.", statusCode: 404);
        }

        if (employee.ResignationDate.HasValue)
        {
            return ApiResponse<EmployeeResponseDto>.Error("This employee has already resigned.", statusCode: 409);
        }

        if (employee.JoiningDate.HasValue && dto.ResignationDate < employee.JoiningDate.Value)
        {
            return ApiResponse<EmployeeResponseDto>.Error("Resignation date cannot be before the joining date.", statusCode: 409);
        }

        if (dto.ResignationDate > _businessTime.Today)
        {
            return ApiResponse<EmployeeResponseDto>.Error("Resignation date cannot be in the future.", statusCode: 409);
        }

        var currentUserId = CurrentUserId;
        if (currentUserId <= 0)
        {
            return ApiResponse<EmployeeResponseDto>.Error("Current user ID is required.", statusCode: 401);
        }

        var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == employee.UserId);
        if (user is null)
        {
            return ApiResponse<EmployeeResponseDto>.Error("User account associated with this employee was not found.", statusCode: 409);
        }

        var oldValues = new
        {
            employee.Id,
            employee.IsActive,
            employee.ResignationDate,
            UserIsActive = user.IsActive
        };

        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var now = _businessTime.UtcNow;
            employee.ResignationDate = dto.ResignationDate;
            employee.IsActive = false;
            employee.UpdatedAt = now;
            user.IsActive = false;
            user.UpdatedAt = now;

            var activeRefreshTokens = await _context.RefreshTokens
                .Where(x => x.UserId == user.Id && x.RevokedAt == null)
                .ToListAsync();

            foreach (var token in activeRefreshTokens)
            {
                token.RevokedAt = now;
            }

            var newValues = new
            {
                employee.Id,
                employee.IsActive,
                employee.ResignationDate,
                UserIsActive = user.IsActive
            };

            await _context.SaveChangesAsync();

            await _auditLogService.LogAsync(
                userId: currentUserId,
                action: "Resign",
                entityName: "Employee",
                entityId: employee.Id,
                oldValues: oldValues,
                newValues: newValues);

            await transaction.CommitAsync();
            var response = await GetByIdAsync(id);
            if(response.IsSuccess)
            {
                response.Message = "Employee resignation completed successfully.";
            }
            return response;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<ApiResponse<EmployeeResponseDto>> AssignRolesAsync(int employeeId, EmployeeRoleAssignmentDto dto)
    {
        var employee = await _context.Employees.FirstOrDefaultAsync(x => x.Id == employeeId);
        if (employee is null)
        {
            return ApiResponse<EmployeeResponseDto>.Error($"Employee with ID {employeeId} not found.", statusCode: 404);
        }

        if (employee.ResignationDate.HasValue || !employee.IsActive)
        {
            return ApiResponse<EmployeeResponseDto>.Error("Roles cannot be assigned to an inactive or resigned employee.", statusCode: 409);
        }

        var currentUserId = CurrentUserId;
        if (currentUserId <= 0)
        {
            return ApiResponse<EmployeeResponseDto>.Error("Current user ID is required.", statusCode: 403);
        }

        var roleIds = dto.RoleIds.Distinct().ToList();
        if (roleIds.Count == 0)
        {
            return ApiResponse<EmployeeResponseDto>.Error("At least one role is required.", statusCode: 409);
        }

        if (!roleIds.Contains(dto.PrimaryRoleId))
        {
            roleIds.Add(dto.PrimaryRoleId);
        }

        var roles = await _context.Roles.Where(x => roleIds.Contains(x.Id)).ToListAsync();
        if (roles.Count != roleIds.Count)
        {
            return ApiResponse<EmployeeResponseDto>.Error("One or more selected roles do not exist.", statusCode: 409);
        }

        var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == employee.UserId);
        if (user is null)
        {
            return ApiResponse<EmployeeResponseDto>.Error("User account associated with this employee was not found.", statusCode: 409);
        }

        var oldValues = new
        {
            employee.PrimaryRoleId,
            RoleIds = await _context.UserRoles
                .Where(x => x.UserId == user.Id)
                .Select(x => x.RoleId)
                .ToListAsync()
        };

        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            employee.PrimaryRoleId = dto.PrimaryRoleId;
            employee.UpdatedAt = _businessTime.UtcNow;
            user.PrimaryRoleId = dto.PrimaryRoleId;
            user.UpdatedAt = _businessTime.UtcNow;

            var existingUserRoles = await _context.UserRoles
                .Where(x => x.UserId == user.Id)
                .ToListAsync();

            _context.UserRoles.RemoveRange(existingUserRoles);

            foreach (var roleId in roleIds)
            {
                _context.UserRoles.Add(new UserRole
                {
                    UserId = user.Id,
                    RoleId = roleId
                });
            }

            var newValues = new
            {
                employee.PrimaryRoleId,
                RoleIds = roleIds
            };

            await _context.SaveChangesAsync();

            await _auditLogService.LogAsync(
                userId: currentUserId,
                action: "AssignRoles",
                entityName: "Employee",
                entityId: employee.Id,
                oldValues: oldValues,
                newValues: newValues);

            await transaction.CommitAsync();

            return await GetByIdAsync(employeeId);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static readonly string[] RequiredImportHeaders = ["Name", "Email", "Mobile", "PrimaryRole", "Department"];

    private static (List<(int RowNumber, EmployeeImportRowDto Dto)> Rows, List<string> Errors) ParseEmployeeImportExcel(Stream stream)
    {
        var rows = new List<(int RowNumber, EmployeeImportRowDto Dto)>();
        var errors = new List<string>();
        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheets.FirstOrDefault();
        if (worksheet is null)
        {
            errors.Add("The Excel workbook contains no worksheets.");
            return (rows, errors);
        }
        var headerRow = worksheet.Row(1);
        var headers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var cell in headerRow.CellsUsed())
        {
            var header = cell.GetString().Trim();
            Console.WriteLine($"Cell: {cell.Address}: '{header}'");
            if (string.IsNullOrWhiteSpace(header))
                continue;

            if (!headers.TryAdd(header, cell.Address.ColumnNumber))
            {
                errors.Add($"Duplicate column header: '{header}'.");
            }
        }

        foreach (var requiredHeader in RequiredImportHeaders)
        {
            if (!headers.ContainsKey(requiredHeader))
            {
                errors.Add($"Missing required column: '{requiredHeader}'.");
            }
        }

        if (errors.Count > 0)
            return (rows, errors);

        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;
        if (lastRow <= 1)
        {
            errors.Add("The worksheet contains no employee rows.");
            return (rows, errors);
        }

        for (var rowNumber = 2; rowNumber <= lastRow; rowNumber++)
        {
            var excelRow = worksheet.Row(rowNumber);

            if (!excelRow.CellsUsed().Any())
                continue;

            string Read(string columnName)
            {
                return headers.TryGetValue(columnName, out var columnNumber) ? excelRow.Cell(columnNumber).GetString().Trim() : string.Empty;
            }

            var dto = new EmployeeImportRowDto
            {
                Name = Read("Name"),
                Email = Read("Email"),
                Mobile = Read("Mobile"),
                PrimaryRole = Read("PrimaryRole"),
                Roles = Read("Roles")
                    .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList(),
                Department = Read("Department"),
                SubDepartment = NullIfEmpty(Read("SubDepartment")),
                Gender = NullIfEmpty(Read("Gender")),
                EmployeeId = NullIfEmpty(Read("EmployeeId")),
                IsActive = true
            };

            var isActiveText = Read("IsActive");
            if (!string.IsNullOrWhiteSpace(isActiveText))
            {
                if (bool.TryParse(isActiveText, out var isActive))
                {
                    dto.IsActive = isActive;
                }
                else if (isActiveText.Equals("Yes", StringComparison.OrdinalIgnoreCase) || isActiveText == "1")
                {
                    dto.IsActive = true;
                }
                else if (isActiveText.Equals("No", StringComparison.OrdinalIgnoreCase) || isActiveText == "0")
                {
                    dto.IsActive = false;
                }
                else
                {
                    errors.Add($"Row {rowNumber}: IsActive must be true/false or Yes/No.");
                }
            }

            if (!TryParseDateOnly(Read("DateOfBirth"), out var dateOfBirth))
            {
                errors.Add($"Row {rowNumber}: Invalid DateOfBirth.");
            }
            else
            {
                dto.DateOfBirth = dateOfBirth;
            }

            if (!TryParseDateOnly(Read("JoiningDate"), out var joiningDate))
            {
                errors.Add($"Row {rowNumber}: Invalid JoiningDate.");
            }
            else
            {
                dto.JoiningDate = joiningDate;
            }

            if (!TryParseDateOnly(Read("ResignationDate"), out var resignationDate))
            {
                errors.Add($"Row {rowNumber}: Invalid ResignationDate.");
            }
            else
            {
                dto.ResignationDate = resignationDate;
            }

            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(
                dto,
                new ValidationContext(dto),
                validationResults,
                validateAllProperties: true);

            if (!isValid)
            {
                errors.AddRange(validationResults.Select(result => $"Row {rowNumber}: {result.ErrorMessage}"));
            }

            rows.Add((rowNumber, dto));
        }

        if (rows.Count == 0 && errors.Count == 0)
        {
            errors.Add("The worksheet contains no employee rows.");
        }

        return (rows, errors);
    }

    private static string? NullIfEmpty(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static bool TryParseDateOnly(string value, out DateOnly? result)
    {
        result = null;

        if (string.IsNullOrWhiteSpace(value))
            return true;

        if (DateOnly.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsed))
        {
            result = parsed;
            return true;
        }

        return false;
    }

    private async Task<(List<ResolvedEmployeeImportRow> ResolvedRows, List<string> Errors)> ResolveEmployeeImportRowsAsync(List<(int RowNumber, EmployeeImportRowDto Dto)> rows)
    {
        var resolvedRows = new List<ResolvedEmployeeImportRow>();
        var errors = new List<string>();

        var roles = await _context.Roles.AsNoTracking().ToListAsync();
        var departments = await _context.Departments.AsNoTracking().Where(d => d.IsActive && !d.IsDeleted).ToListAsync();
        var normalizedEmails = rows.Select(r => r.Dto.Email.Trim().ToLowerInvariant()).ToList();

        var duplicateEmployeeIds = rows.Select(r => new {
            r.RowNumber,
            EmployeeId = r.Dto.EmployeeId?.Trim()
        }).GroupBy(x => x.EmployeeId, StringComparer.OrdinalIgnoreCase).Where(group => group.Count() > 1);

        foreach (var group in duplicateEmployeeIds)
        {
            var rowNumbers = string.Join(", ", group.Select(x => x.RowNumber));
            errors.Add($"Employee ID '{group.Key}' is duplicated in Excel rows: {rowNumbers}.");
        }

        var importedEmployeeIds = rows.Select(r => r.Dto.EmployeeId?.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        var existingEmployeeIds = await _context.Employees
            .AsNoTracking()
            .Where(e => e.EmployeeId != null && importedEmployeeIds.Contains(e.EmployeeId))
            .Select(e => e.EmployeeId!)
            .ToListAsync();

        var existingEmployeeIdSet = new HashSet<string>(existingEmployeeIds.Select(id => id.Trim()),StringComparer.OrdinalIgnoreCase);

        foreach (var row in rows)
        {
            var employeeId = row.Dto.EmployeeId?.Trim();

            if (!string.IsNullOrEmpty(employeeId) && existingEmployeeIdSet.Contains(employeeId))
            {
                errors.Add($"Row {row.RowNumber}: Employee ID '{employeeId}' already exists.");
            }
        }

        foreach (var duplicateEmail in normalizedEmails.GroupBy(email => email).Where(group => group.Count() > 1).Select(group => group.Key))
        {
            errors.Add($"Email '{duplicateEmail}' appears more than once in the Excel file.");
        }

        foreach (var row in rows)
        {
            var dto = row.Dto;
            var rowNumber = row.RowNumber;
            var email = dto.Email.Trim().ToLowerInvariant();

            if (await _context.Employees.AnyAsync(e => e.Email.ToLower() == email) || await _context.Users.AnyAsync(u => u.Email.ToLower() == email))
            {
                errors.Add($"Row {rowNumber}: Email '{dto.Email}' already exists.");
            }

            var primaryRoleMatches = roles.Where(r => string.Equals(r.Name.Trim(), dto.PrimaryRole.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            if (primaryRoleMatches.Count != 1)
            {
                errors.Add(primaryRoleMatches.Count == 0
                    ? $"Row {rowNumber}: Primary role '{dto.PrimaryRole}' was not found."
                    : $"Row {rowNumber}: Primary role '{dto.PrimaryRole}' is ambiguous.");

                continue;
            }

            var primaryRole = primaryRoleMatches[0];
            var roleIds = new HashSet<int> { primaryRole.Id };
            foreach (var roleName in dto.Roles)
            {
                var matches = roles
                    .Where(r => string.Equals(r.Name.Trim(), roleName.Trim(), StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (matches.Count != 1)
                {
                    errors.Add(matches.Count == 0 ? $"Row {rowNumber}: Role '{roleName}' was not found." : $"Row {rowNumber}: Role '{roleName}' is ambiguous.");

                    continue;
                }

                roleIds.Add(matches[0].Id);
            }

            var departmentMatches = departments
                .Where(d => string.Equals(d.Name.Trim(), dto.Department.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (departmentMatches.Count != 1)
            {
                errors.Add(departmentMatches.Count == 0 ? $"Row {rowNumber}: Department '{dto.Department}' was not found or is inactive." : $"Row {rowNumber}: Department '{dto.Department}' is ambiguous.");

                continue;
            }

            var department = departmentMatches[0];
            var children = departments.Where(d => d.ParentDepartmentId == department.Id).ToList();
            int? subDepartmentId = null;
            if (children.Count > 0 && string.IsNullOrWhiteSpace(dto.SubDepartment))
            {
                errors.Add($"Row {rowNumber}: SubDepartment is required for '{department.Name}'.");
                continue;
            }

            if (!string.IsNullOrWhiteSpace(dto.SubDepartment))
            {
                var subDepartmentMatches = children
                    .Where(d => string.Equals(d.Name.Trim(), dto.SubDepartment.Trim(), StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (subDepartmentMatches.Count != 1)
                {
                    errors.Add(subDepartmentMatches.Count == 0 ? $"Row {rowNumber}: SubDepartment '{dto.SubDepartment}' was not found under '{department.Name}'." : $"Row {rowNumber}: SubDepartment '{dto.SubDepartment}' is ambiguous under '{department.Name}'.");

                    continue;
                }

                subDepartmentId = subDepartmentMatches[0].Id;
            }

            resolvedRows.Add(new ResolvedEmployeeImportRow
            {
                RowNumber = rowNumber,
                Employee = dto,
                PrimaryRoleId = primaryRole.Id,
                RoleIds = roleIds.ToList(),
                DepartmentId = department.Id,
                SubDepartmentId = subDepartmentId
            });
        }

        return (resolvedRows, errors);
    }

    public async Task<(bool Success, List<string> Errors, int ImportedCount)> ImportAsync(IFormFile file)
    {
        var errors = new List<string>();

        if (file is null || file.Length == 0)
        {
            errors.Add("Please upload a non-empty Excel file.");
            return (false, errors, 0);
        }

        if (!string.Equals(Path.GetExtension(file.FileName),".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            errors.Add("Only .xlsx files are supported.");
            return (false, errors, 0);
        }

        if (file.Length > 5 * 1024 * 1024)
        {
            errors.Add("The Excel file cannot exceed 5 MB.");
            return (false, errors, 0);
        }

        List<(int RowNumber, EmployeeImportRowDto Dto)> parsedRows;

        try
        {
            await using var stream = file.OpenReadStream();

            var parseResult = ParseEmployeeImportExcel(stream);
            parsedRows = parseResult.Rows;
            errors.AddRange(parseResult.Errors);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Console.WriteLine($"Excel import error: {ex}");
            errors.Add("The uploaded file could not be read as a valid Excel workbook.");
            return (false, errors, 0);
        }

        if (errors.Count > 0)
            return (false, errors, 0);

        if (parsedRows.Count > 5000)
        {
            errors.Add("A maximum of 5,000 employee rows can be imported at once.");
            return (false, errors, 0);
        }

        var resolvedResult = await ResolveEmployeeImportRowsAsync(parsedRows);
        errors.AddRange(resolvedResult.Errors);

        if (errors.Count > 0)
            return (false, errors, 0);

        var currentUserId = CurrentUserId;
        if (currentUserId <= 0)
        {
            errors.Add("The current user could not be identified.");
            return (false, errors, 0);
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            foreach (var resolved in resolvedResult.ResolvedRows)
            {
                var dto = resolved.Employee;
                var now = _businessTime.UtcNow;
                var email = dto.Email.Trim().ToLowerInvariant();
                var user = new User
                {
                    Name = dto.Name.Trim(),
                    Email = email,
                    PrimaryRoleId = resolved.PrimaryRoleId,
                    IsActive = dto.IsActive,
                    CreatedAt = now,
                    UpdatedAt = now
                };

                user.PasswordHash = _passwordHasher.HashPassword(user, "Welcome@1234");
                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                var employee = new Employee
                {
                    UserId = user.Id,
                    Name = dto.Name.Trim(),
                    Email = email,
                    Mobile = dto.Mobile.Trim(),
                    PrimaryRoleId = resolved.PrimaryRoleId,
                    Gender = dto.Gender,
                    DateOfBirth = dto.DateOfBirth,
                    JoiningDate = dto.JoiningDate,
                    EmployeeId = dto.EmployeeId,
                    ResignationDate = dto.ResignationDate,
                    IsActive = dto.IsActive,
                    CreatedAt = now,
                    UpdatedAt = now,
                    CreatedBy = currentUserId
                };

                _context.Employees.Add(employee);
                await _context.SaveChangesAsync();

                foreach (var roleId in resolved.RoleIds.Distinct())
                {
                    _context.UserRoles.Add(new UserRole
                    {
                        UserId = user.Id,
                        RoleId = roleId
                    });
                }

                _context.EmployeeDepartments.Add(new EmployeeDepartment
                {
                    EmployeeId = employee.Id,
                    DepartmentId = resolved.DepartmentId,
                    SubDepartmentId = resolved.SubDepartmentId,
                    IsPrimary = true,
                    CreatedAt = now,
                    UpdatedAt = now
                });

                await _context.SaveChangesAsync();

                await _auditLogService.LogAsync(currentUserId, "Create", "Employee", employee.Id, null, new {
                    employee.Id,
                    employee.Name,
                    employee.Email,
                    employee.EmployeeId,
                    employee.PrimaryRoleId,
                    employee.IsActive
                });
            }

            await transaction.CommitAsync();
            return (true, new List<string>(), resolvedResult.ResolvedRows.Count);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<EmployeeExportDto>> GetEmployeesForExportAsync()
    {
        return await _context.Employees.AsNoTracking().Where(e => !e.IsDeleted).Select(e => new EmployeeExportDto {
            EmployeeId = e.EmployeeId,
            Name = e.Name,
            Email = e.Email,
            Mobile = e.Mobile,
            Designation = e.Designation,
            PrimaryRole = e.PrimaryRole.Name,

            Department = e.EmployeeDepartments.Where(ed => ed.IsPrimary).Select(ed => ed.Department.Name).FirstOrDefault() ?? string.Empty,
            SubDepartment = e.EmployeeDepartments.Where(ed => ed.IsPrimary)
                .Select(ed => ed.SubDepartment != null ? ed.SubDepartment.Name  : null)
                .FirstOrDefault(),

            Gender = e.Gender,
            DateOfBirth = e.DateOfBirth,
            JoiningDate = e.JoiningDate,
            ResignationDate = e.ResignationDate,
            IsActive = e.IsActive
        }).OrderBy(e => e.Name).ToListAsync();
    }

    public async Task<byte[]> ExportEmployeesAsync()
    {
        var employees = await GetEmployeesForExportAsync();
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Employees");

        var headers = new[] { "Employee ID", "Name", "Email", "Mobile", "Primary Role", "Designation", "Department", "SubDepartment", "Gender", "Date Of Birth", "Joining Date", "Resignation Date", "Is Active" };

        for (var i = 0; i < headers.Length; i++)
        {
            worksheet.Cell(1, i + 1).Value = headers[i];
        }

        for (var i = 0; i < employees.Count; i++)
        {
            var employee = employees[i];
            var row = i + 2;

            worksheet.Cell(row, 1).Value = employee.EmployeeId ?? string.Empty;
            worksheet.Cell(row, 2).Value = employee.Name;
            worksheet.Cell(row, 3).Value = employee.Email;
            worksheet.Cell(row, 4).Value = employee.Mobile;
            worksheet.Cell(row, 5).Value = employee.PrimaryRole;
            worksheet.Cell(row, 6).Value = employee.Designation;
            worksheet.Cell(row, 7).Value = employee.Department;
            worksheet.Cell(row, 8).Value = employee.SubDepartment ?? string.Empty;
            worksheet.Cell(row, 9).Value = employee.Gender ?? string.Empty;

            if (employee.DateOfBirth.HasValue)
                worksheet.Cell(row, 10).Value = employee.DateOfBirth.Value.ToDateTime(TimeOnly.MinValue);

            if (employee.JoiningDate.HasValue)
                worksheet.Cell(row, 11).Value = employee.JoiningDate.Value.ToDateTime(TimeOnly.MinValue);

            if (employee.ResignationDate.HasValue)
                worksheet.Cell(row, 12).Value = employee.ResignationDate.Value.ToDateTime(TimeOnly.MinValue);

            worksheet.Cell(row, 13).Value = employee.IsActive;
        }

        var headerRange = worksheet.Range(1, 1, 1, headers.Length);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.LightBlue;

        worksheet.RangeUsed()?.SetAutoFilter();
        worksheet.SheetView.FreezeRows(1);
        worksheet.Columns().AdjustToContents();

        // Date formatting
        worksheet.Column(10).Style.DateFormat.Format = "yyyy-mm-dd";
        worksheet.Column(11).Style.DateFormat.Format = "yyyy-mm-dd";
        worksheet.Column(12).Style.DateFormat.Format = "yyyy-mm-dd";

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return stream.ToArray();
    }
}