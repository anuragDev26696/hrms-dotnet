using EmployeeManagement.Api.Authorization;
using EmployeeManagement.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Data.Seed;

public static class RbacSeeder
{
    public static async Task SeedAsync(AppDbContext context)
    {
        // await SeedRolesAsync(context);
        await SeedPermissionsAsync(context);
        await SeedRolePermissionsAsync(context);
        // await SeedSuperAdminAsync(context);
    }

    private static async Task SeedRolesAsync(AppDbContext context)
    {
        var roles = new[]
        {
            Roles.SuperAdmin,
            Roles.Admin,
            Roles.Employee,
            Roles.ChiefExecutiveOfficer,
            Roles.ChiefFinancialOfficer,
            Roles.ChiefOperatingOfficer,
            Roles.ChiefTechnologyOfficer,
            Roles.Contractor,
            Roles.CustomerSupport,
            Roles.Developer,
            Roles.Finance,
            Roles.Guest,
            Roles.HR,
            Roles.Intern,
            Roles.Legal,
            Roles.Manager,
            Roles.Marketing,
            Roles.ProjectManager,
            Roles.Tester,
            Roles.Sales
        };

        foreach (var roleName in roles)
        {
            if (!await context.Roles.AnyAsync(x => x.Name == roleName))
            {
                context.Roles.Add(new Role { Name = roleName });
            }
        }

        await context.SaveChangesAsync();
    }

    private static async Task SeedPermissionsAsync(AppDbContext context)
    {
        var permissions = new[]
        {
            // (Permissions.EmployeeView, "View employee records"),
            // (Permissions.EmployeeCreate, "Create employee records"),
            // (Permissions.EmployeeUpdate, "Update employee records"),
            // (Permissions.EmployeeDelete, "Delete employee records"),
            // (Permissions.EmployeeStatusChange, "Change employee status"),
            // (Permissions.EmployeeAssignRoles, "Assign roles to employees"),

            // (Permissions.DepartmentView, "View department records"),
            // (Permissions.DepartmentCreate, "Create department records"),
            // (Permissions.DepartmentUpdate, "Update department records"),
            // (Permissions.DepartmentDelete, "Delete department records"),

            // (Permissions.PermissionView, "View permission records"),
            // (Permissions.PermissionCreate, "Create permission records"),
            // (Permissions.PermissionUpdate, "Update permission records"),
            // (Permissions.PermissionDelete, "Delete permission records"),

            // (Permissions.RoleCreate, "Create role records"),
            // (Permissions.RoleView, "View role records"),
            // (Permissions.RoleUpdate, "Update role records"),
            // (Permissions.RoleDelete, "Delete role records"),
            // (Permissions.UserViewSessions, "View user sessions"),

            // (Permissions.LeaveTypeCreate, "Create leave types"),
            // (Permissions.LeaveTypeUpdate, "Update leave types"),
            // (Permissions.LeaveTypeDelete, "Delete leave types"),

            // (Permissions.LeavePolicyManage, "Manage leave policies"),
            // (Permissions.HolidayManage, "Manage holidays"),

            // (Permissions.LeaveViewAll, "View all user's leaves"),
            // (Permissions.LeaveUpdate, "Update pending leave applications"),
            // (Permissions.LeaveCancel, "Cancel leave applications"),
            // (Permissions.LeaveApprove, "Approve or reject leave applications"),
            // (Permissions.LeaveBalanceManage, "Generate and manage leave balances"),
            // (Permissions.AttendanceViewAll, "View attendance records of all employees."),
            // (Permissions.AttendanceManage, "Manually mark and correct employee attendance."),

            // (Permissions.AttendanceRequestViewAll, "View attendance correction requests of all employees."),
            // (Permissions.AttendanceRequestApprove, "Approve or reject employee attendance correction requests."),
            // (Permissions.ShiftView, "View shift records"),
            // (Permissions.ShiftCreate, "Create shift records"),
            // (Permissions.ShiftUpdate, "Update shift records"),
            // (Permissions.ShiftStatusChange, "Activate or deactivate shifts"),
            // (Permissions.ShiftAssignmentView, "View employee shift assignments"),
            // (Permissions.ShiftAssignmentCreate, "Assign shifts to employees"),
            (Permissions.ShiftChangeRequestCreate, "Submit shift change requests"),
            (Permissions.ShiftChangeRequestViewOwn, "View own shift change requests"),
            (Permissions.ShiftChangeRequestViewAll, "View all employee shift change requests"),
            (Permissions.ShiftChangeRequestReview, "Approve or reject shift change requests"),
        };

        foreach (var (name, description) in permissions)
        {
            var parts = name.Split('.', 2);
            if (parts.Length != 2)
            {
                throw new InvalidOperationException($"Invalid permission name: {name}");
            }
            var resource = parts[0];
            var action = parts[1];
            var permission = await context.Permissions.SingleOrDefaultAsync(p => p.Resource == resource && p.Action == action);
            if(permission is null)
            {
                permission = new Permission { Name = $"{resource}.{action}", Resource = resource, Action = action, Description = description };
                context.Permissions.Add(permission);
            } else
            {
                permission.Name = $"{resource}.{action}";
                permission.Description = description;
            }
            var obsoleteNames = new[]
            {
                Permissions.PermissionCreate,
                Permissions.PermissionUpdate,
                Permissions.PermissionDelete
            };
            var obsoletePermissions = await context.Permissions.Where(p => obsoleteNames.Contains(p.Name)).ToListAsync();
            if (obsoletePermissions.Count > 0)
            {
                var obsoleteIds = obsoletePermissions.Select(p => p.Id).ToList();
                var roleAssignments = await context.RolePermissions
                    .Where(rp => obsoleteIds.Contains(rp.PermissionId))
                    .ToListAsync();

                context.RolePermissions.RemoveRange(roleAssignments);
                context.Permissions.RemoveRange(obsoletePermissions);
            }
        }

        await context.SaveChangesAsync();
    }

    private static async Task SeedRolePermissionsAsync(AppDbContext context)
    {
        var rolePermissions = new Dictionary<string, string[]>
        {
            [Roles.SuperAdmin] = [Permissions.EmployeeView, Permissions.EmployeeCreate, Permissions.EmployeeUpdate, Permissions.EmployeeDelete, Permissions.EmployeeStatusChange, Permissions.EmployeeAssignRoles, Permissions.DepartmentView, Permissions.DepartmentCreate, Permissions.DepartmentUpdate, Permissions.DepartmentDelete, Permissions.PermissionView, Permissions.RoleCreate, Permissions.RoleView, Permissions.RoleUpdate, Permissions.RoleDelete, Permissions.UserViewSessions, Permissions.LeaveTypeCreate, Permissions.LeaveTypeUpdate, Permissions.LeaveTypeDelete, Permissions.LeavePolicyManage, Permissions.HolidayManage, Permissions.LeaveUpdate, Permissions.LeaveViewAll, Permissions.LeaveCancel, Permissions.LeaveApprove, Permissions.LeaveBalanceManage,Permissions.ShiftView, Permissions.ShiftCreate, Permissions.ShiftUpdate, Permissions.ShiftStatusChange, Permissions.ShiftAssignmentView, Permissions.ShiftAssignmentCreate, Permissions.ShiftChangeRequestCreate,Permissions.ShiftChangeRequestViewOwn, Permissions.ShiftChangeRequestViewAll, Permissions.ShiftChangeRequestReview,],

            [Roles.Admin] = [Permissions.EmployeeView, Permissions.EmployeeCreate, Permissions.EmployeeUpdate, Permissions.EmployeeDelete, Permissions.EmployeeStatusChange, Permissions.EmployeeAssignRoles, Permissions.DepartmentView, Permissions.DepartmentCreate, Permissions.DepartmentUpdate, Permissions.DepartmentDelete, Permissions.PermissionView, Permissions.RoleCreate, Permissions.RoleView, Permissions.RoleUpdate, Permissions.RoleDelete, Permissions.UserViewSessions, Permissions.LeaveTypeCreate, Permissions.LeaveTypeUpdate, Permissions.LeaveTypeDelete, Permissions.LeavePolicyManage, Permissions.HolidayManage, Permissions.LeaveUpdate, Permissions.LeaveViewAll, Permissions.LeaveCancel, Permissions.LeaveApprove, Permissions.LeaveBalanceManage, Permissions.AttendanceViewAll, Permissions.AttendanceManage, Permissions.AttendanceRequestViewAll, Permissions.AttendanceRequestApprove,Permissions.ShiftView, Permissions.ShiftCreate, Permissions.ShiftUpdate, Permissions.ShiftStatusChange, Permissions.ShiftAssignmentView, Permissions.ShiftAssignmentCreate, Permissions.ShiftChangeRequestCreate,Permissions.ShiftChangeRequestViewOwn, Permissions.ShiftChangeRequestViewAll, Permissions.ShiftChangeRequestReview,],
            [Roles.Manager] = [Permissions.EmployeeView, Permissions.EmployeeCreate,Permissions.EmployeeUpdate, Permissions.EmployeeStatusChange, Permissions.EmployeeAssignRoles, Permissions.DepartmentView, Permissions.LeaveTypeCreate, Permissions.LeaveTypeUpdate, Permissions.LeaveTypeDelete, Permissions.LeavePolicyManage, Permissions.HolidayManage, Permissions.LeaveUpdate, Permissions.LeaveViewAll, Permissions.LeaveCancel, Permissions.LeaveApprove, Permissions.LeaveBalanceManage, Permissions.AttendanceViewAll, Permissions.AttendanceManage, Permissions.AttendanceRequestViewAll, Permissions.AttendanceRequestApprove,Permissions.ShiftView, Permissions.ShiftCreate, Permissions.ShiftUpdate, Permissions.ShiftStatusChange, Permissions.ShiftAssignmentView, Permissions.ShiftAssignmentCreate, Permissions.ShiftChangeRequestCreate,Permissions.ShiftChangeRequestViewOwn, Permissions.ShiftChangeRequestViewAll, Permissions.ShiftChangeRequestReview,
            ],
            [Roles.HR] = [Permissions.EmployeeView, Permissions.EmployeeCreate, Permissions.EmployeeUpdate, Permissions.EmployeeStatusChange, Permissions.EmployeeAssignRoles, Permissions.DepartmentView, Permissions.LeaveTypeCreate, Permissions.LeaveTypeUpdate, Permissions.LeaveTypeDelete, Permissions.LeavePolicyManage, Permissions.HolidayManage, Permissions.LeaveUpdate, Permissions.LeaveViewAll, Permissions.LeaveCancel, Permissions.LeaveApprove, Permissions.LeaveBalanceManage, Permissions.AttendanceViewAll, Permissions.AttendanceManage, Permissions.AttendanceRequestViewAll, Permissions.AttendanceRequestApprove,Permissions.ShiftView, Permissions.ShiftCreate, Permissions.ShiftUpdate, Permissions.ShiftStatusChange, Permissions.ShiftAssignmentView, Permissions.ShiftAssignmentCreate, Permissions.ShiftChangeRequestCreate, Permissions.ShiftChangeRequestViewOwn, Permissions.ShiftChangeRequestViewAll, Permissions.ShiftChangeRequestReview,],
            [Roles.Employee] = [Permissions.EmployeeView, Permissions.DepartmentView, Permissions.ShiftChangeRequestCreate,],
            [Roles.Guest] =[ Permissions.EmployeeView, Permissions.DepartmentView ]
        };

        foreach (var rolePermission in rolePermissions)
        {
            var role = await context.Roles.SingleAsync(x => x.Name == rolePermission.Key);
            foreach (var permissionName in rolePermission.Value)
            {
                var permission = await context.Permissions.SingleAsync(x => x.Name == permissionName);
                await AddRolePermissionIfMissingAsync(context, role.Id, permission.Id);
            }
        }

        await context.SaveChangesAsync();
    }

    private static async Task AddRolePermissionIfMissingAsync(AppDbContext context, int roleId, int permissionId)
    {
        var exists = await context.RolePermissions.AnyAsync(x => x.RoleId == roleId && x.PermissionId == permissionId);
        if (!exists)
        {
            context.RolePermissions.Add(new RolePermission
            {
                RoleId = roleId,
                PermissionId = permissionId
            });
        }
    }

    private static async Task SeedSuperAdminAsync(AppDbContext context)
    {
        const string email = "superadmin@yopmail.com";
        var existingUser = await context.Users.FirstOrDefaultAsync(x => x.Email == email);

        if (existingUser is not null)
        {
            return;
        }

        var superAdminRole = await context.Roles.SingleAsync(x => x.Name == Roles.SuperAdmin);

        var superAdmin = new User
        {
            Name = "Super Admin",
            Email = email,
            PrimaryRoleId = superAdminRole.Id,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var passwordHasher = new PasswordHasher<User>();
        superAdmin.PasswordHash = passwordHasher.HashPassword(superAdmin, "Welcome@1234");
        context.Users.Add(superAdmin);
        await context.SaveChangesAsync();

        context.UserRoles.Add(new UserRole {
            UserId = superAdmin.Id,
            RoleId = superAdminRole.Id
        });

        await context.SaveChangesAsync();
    }
}