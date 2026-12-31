using Microsoft.AspNetCore.Authorization;

namespace EmployeeManagement.Api.Authorization.Policies;

public static class AuthorizationPolicies
{
    public const string EmployeeView = "EmployeeView";
    public const string EmployeeCreate = "EmployeeCreate";
    public const string EmployeeUpdate = "EmployeeUpdate";
    public const string EmployeeDelete = "EmployeeDelete";
    public const string EmployeeStatusChange = "EmployeeStatusChange";
    public const string EmployeeAssignRoles = "EmployeeAssignRoles";
    public const string DepartmentView = "DepartmentView";
    public const string DepartmentCreate = "DepartmentCreate";
    public const string DepartmentUpdate = "DepartmentUpdate";
    public const string DepartmentDelete = "DepartmentDelete";
    public const string RoleView = "RoleView";
    public const string RoleCreate = "RoleCreate";
    public const string RoleUpdate = "RoleUpdate";
    public const string RoleDelete = "RoleDelete";
    public const string PermissionView = "PermissionView";
    public const string PermissionCreate = "PermissionCreate";
    public const string PermissionUpdate = "PermissionUpdate";
    public const string PermissionDelete = "PermissionDelete";
    public const string UserViewSessions = "UserViewSessions";

    public const string LeaveTypeCreate = "LeaveTypeCreate";
    public const string LeaveTypeUpdate = "LeaveTypeUpdate";
    public const string LeaveTypeDelete = "LeaveTypeDelete";
    public const string LeaveViewAll = "LeaveViewAll";
    public const string LeavePolicyManage = "LeavePolicyManage";
    public const string HolidayManage = "HolidayManage";
    public const string LeaveUpdate = "LeaveUpdate";
    public const string LeaveCancel = "LeaveCancel";
    public const string LeaveApprove = "LeaveApprove";
    public const string LeaveBalanceManage = "LeaveBalanceManage";
    public const string AttendanceViewAll = "AttendanceViewAll";
    public const string AttendanceManage = "AttendanceManage";
    public const string AttendanceRequestViewAll = "AttendanceRequestViewAll";
    public const string AttendanceRequestApprove = "AttendanceRequestApprove";
    public const string ShiftView = "ShiftView";
    public const string ShiftCreate = "ShiftCreate";
    public const string ShiftUpdate = "ShiftUpdate";
    public const string ShiftStatusChange = "ShiftStatusChange";
    public const string ShiftAssignmentView = "ShiftAssignmentView";
    public const string ShiftAssignmentCreate = "ShiftAssignmentCreate";
    public const string ShiftChangeRequestCreate = "ShiftChangeRequestCreate";
    public const string ShiftChangeRequestViewOwn = "ShiftChangeRequestViewOwn";
    public const string ShiftChangeRequestViewAll = "ShiftChangeRequestViewAll";
    public const string ShiftChangeRequestReview = "ShiftChangeRequestReview";

    public static void Configure(AuthorizationOptions options)
    {
        options.AddPolicy(EmployeeView, policy => {
            policy.RequireClaim("permission", Permissions.EmployeeView);
        });

        options.AddPolicy(EmployeeCreate, policy => {
            policy.RequireClaim("permission", Permissions.EmployeeCreate);
        });

        options.AddPolicy(Permissions.EmployeeUpdate, policy => {
            policy.RequireClaim("permission", Permissions.EmployeeUpdate);
        });

        options.AddPolicy(EmployeeDelete, policy => {
            policy.RequireClaim("permission", Permissions.EmployeeDelete);
        });

        options.AddPolicy(EmployeeStatusChange, policy => {
            policy.RequireClaim("permission", Permissions.EmployeeStatusChange);
        });
        
        options.AddPolicy(EmployeeAssignRoles, policy => {
            policy.RequireClaim("permission", Permissions.EmployeeAssignRoles);
        });

        options.AddPolicy(DepartmentView, policy => {
            policy.RequireClaim("permission", Permissions.DepartmentView);
        });

        options.AddPolicy(DepartmentCreate, policy => {
            policy.RequireClaim("permission", Permissions.DepartmentCreate);
        });

        options.AddPolicy(DepartmentUpdate, policy => {
            policy.RequireClaim("permission", Permissions.DepartmentUpdate);
        });

        options.AddPolicy(DepartmentDelete, policy => {
            policy.RequireClaim("permission", Permissions.DepartmentDelete);
        });

        options.AddPolicy(RoleView, policy => {
            policy.RequireClaim("permission", Permissions.RoleView);
        });

        options.AddPolicy(RoleCreate, policy => {
            policy.RequireClaim("permission", Permissions.RoleCreate);
        });

        options.AddPolicy(RoleUpdate, policy => {
            policy.RequireClaim("permission", Permissions.RoleUpdate);
        });

        options.AddPolicy(RoleDelete, policy => {
            policy.RequireClaim("permission", Permissions.RoleDelete);
        });

        options.AddPolicy(PermissionView, policy => {
            policy.RequireClaim("permission", Permissions.PermissionView);
        });

        options.AddPolicy(PermissionCreate, policy => {
            policy.RequireClaim("permission", Permissions.PermissionCreate);
        });

        options.AddPolicy(PermissionUpdate, policy => {
            policy.RequireClaim("permission", Permissions.PermissionUpdate);
        });

        options.AddPolicy(PermissionDelete, policy => {
            policy.RequireClaim("permission", Permissions.PermissionDelete);
        });

        options.AddPolicy(UserViewSessions, policy => {
            policy.RequireClaim("permission", Permissions.UserViewSessions);
        });

        options.AddPolicy(LeaveTypeCreate, policy => policy.RequireClaim("permission", Permissions.LeaveTypeCreate));
        options.AddPolicy(LeaveTypeUpdate, policy => policy.RequireClaim("permission", Permissions.LeaveTypeUpdate));
        options.AddPolicy(LeaveTypeDelete, policy => policy.RequireClaim("permission", Permissions.LeaveTypeDelete));
        options.AddPolicy(LeaveViewAll, policy =>policy.RequireClaim("permission", Permissions.LeaveViewAll));

        options.AddPolicy(LeavePolicyManage, policy => policy.RequireClaim("permission", Permissions.LeavePolicyManage));
        options.AddPolicy(HolidayManage, policy => policy.RequireClaim("permission", Permissions.HolidayManage));

        options.AddPolicy(LeaveUpdate, policy => policy.RequireClaim("permission", Permissions.LeaveUpdate));
        options.AddPolicy(LeaveCancel, policy => policy.RequireClaim("permission", Permissions.LeaveCancel));
        options.AddPolicy(LeaveApprove, policy => policy.RequireClaim("permission", Permissions.LeaveApprove));

        options.AddPolicy(LeaveBalanceManage, policy => policy.RequireClaim("permission", Permissions.LeaveBalanceManage));
        options.AddPolicy(AttendanceViewAll, policy => policy.RequireClaim("permission", Permissions.AttendanceViewAll));
        options.AddPolicy(AttendanceManage, policy => policy.RequireClaim("permission", Permissions.AttendanceManage));
        options.AddPolicy(AttendanceRequestViewAll, policy => policy.RequireClaim("permission", Permissions.AttendanceRequestViewAll));
        options.AddPolicy(AttendanceRequestApprove, policy => policy.RequireClaim("permission", Permissions.AttendanceRequestApprove));

        options.AddPolicy(ShiftView, policy => policy.RequireClaim("permission", Permissions.ShiftView));
        options.AddPolicy(ShiftCreate, policy => policy.RequireClaim("permission", Permissions.ShiftCreate));
        options.AddPolicy(ShiftUpdate, policy => policy.RequireClaim("permission", Permissions.ShiftUpdate));
        options.AddPolicy(ShiftStatusChange, policy => policy.RequireClaim("permission", Permissions.ShiftStatusChange));
        options.AddPolicy(ShiftAssignmentView, policy => policy.RequireClaim("permission", Permissions.ShiftAssignmentView));
        options.AddPolicy(ShiftAssignmentCreate, policy => policy.RequireClaim("permission", Permissions.ShiftAssignmentCreate));
        options.AddPolicy(ShiftChangeRequestCreate, policy => policy.RequireClaim("permission", Permissions.ShiftChangeRequestCreate));
        options.AddPolicy(ShiftChangeRequestViewOwn, policy => policy.RequireClaim("permission", Permissions.ShiftChangeRequestViewOwn));
        options.AddPolicy(ShiftChangeRequestViewAll, policy => policy.RequireClaim("permission", Permissions.ShiftChangeRequestViewAll));
        options.AddPolicy(ShiftChangeRequestReview, policy => policy.RequireClaim("permission", Permissions.ShiftChangeRequestReview));
    }
}