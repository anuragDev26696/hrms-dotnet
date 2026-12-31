using EmployeeManagement.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Api.Data;

public class AppDbContext: DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options): base(options) {}
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<EmployeeDepartment> EmployeeDepartments => Set<EmployeeDepartment>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PasswordResetToken> PasswordResetTokens { get; set; } = null!;
    public DbSet<AuditLog> AuditLogs { get; set; } = null!;
    public DbSet<LeaveType> LeaveTypes { get; set; }
    public DbSet<LeavePolicy> LeavePolicies { get; set; }
    public DbSet<LeaveBalance> LeaveBalance { get; set; }
    public DbSet<LeaveApplication> LeaveApplications { get; set; }
    public DbSet<LeaveApprovalHistory> LeaveApprovalHistories { get; set; }
    public DbSet<Holiday> Holidays { get; set; }
    public DbSet<LeaveApplicationBalanceAllocation> LeaveApplicationBalanceAllocations { get; set; }
    public DbSet<LeaveBalanceCredit> LeaveBalanceCredits { get; set; }
    public DbSet<Attendance> Attendances { get; set; }
    public DbSet<AttendanceSession> AttendanceSessions { get; set; }
    public DbSet<AttendanceRequest> AttendanceRequests => Set<AttendanceRequest>();
    public DbSet<AttendanceRequestSession> AttendanceRequestSessions => Set<AttendanceRequestSession>();
    public DbSet<Shift> Shifts { get; set; }
    public DbSet<ShiftAssignment> EmployeeShiftAssignments => Set<ShiftAssignment>();
    public DbSet<ShiftChangeRequest> ShiftChangeRequests { get; set; }
    public DbSet<ShiftAssignmentHistory> ShiftAssignmentHistories => Set<ShiftAssignmentHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // modelBuilder.ApplyConfiguration(new EmployeeConfiguration());
        // modelBuilder.ApplyConfiguration(new UserConfiguration());
        // modelBuilder.ApplyConfiguration(new PermissionConfiguration());
        // modelBuilder.ApplyConfiguration(new RolePermissionConfiguration());
        // modelBuilder.ApplyConfiguration(new UserRoleConfiguration());
        // modelBuilder.ApplyConfiguration(new RoleConfiguration());
        // modelBuilder.ApplyConfiguration(new EmployeeDepartmentConfiguration());
        // modelBuilder.ApplyConfiguration(new DepartmentConfiguration());
        // modelBuilder.ApplyConfiguration(new RefreshTokenConfiguration());
        // modelBuilder.ApplyConfiguration(new PasswordResetTokenConfiguration());

        // modelBuilder.ApplyConfiguration(new AuditLogConfiguration());

        // modelBuilder.ApplyConfiguration(new LeaveTypeConfiguration());
        // modelBuilder.ApplyConfiguration(new LeavePolicyConfiguration());
        // modelBuilder.ApplyConfiguration(new LeaveBalanceConfiguration());
        // modelBuilder.ApplyConfiguration(new LeaveApplicationConfig());
        // modelBuilder.ApplyConfiguration(new LeaveApprovalHistoryConfiguration());
        // modelBuilder.ApplyConfiguration(new HolidayConfiguration());
        // modelBuilder.ApplyConfiguration(new LeaveApplicationBalanceAllocationConfig());
        // modelBuilder.ApplyConfiguration(new LeaveBalanceCreditConfiguration());
        
        // modelBuilder.ApplyConfiguration(new AttendanceConfiguration());
        // modelBuilder.ApplyConfiguration(new AttendanceSessionConfiguration());
        // modelBuilder.ApplyConfiguration(new AttendanceRequestConfiguration());
        // modelBuilder.ApplyConfiguration(new AttendanceRequestSessionConfiguration());
        // // AttendanceRequest
        // modelBuilder.ApplyConfiguration(new ShiftConfiguration());
    }
}