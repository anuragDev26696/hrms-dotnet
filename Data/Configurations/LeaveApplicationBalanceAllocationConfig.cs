using EmployeeManagement.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeManagement.Api.Data.Configurations;

public class LeaveApplicationBalanceAllocationConfig : IEntityTypeConfiguration<LeaveApplicationBalanceAllocation>
{
    public void Configure(EntityTypeBuilder<LeaveApplicationBalanceAllocation> entity)
    {
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Days).HasPrecision(8, 2);
        entity.HasIndex(x => new {
            x.LeaveApplicationId,
            x.EmployeeLeaveBalanceId
        }).IsUnique();

        entity.HasOne(x => x.LeaveApplication)
            .WithMany(x => x.BalanceAllocations)
            .HasForeignKey(x => x.LeaveApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(x => x.EmployeeLeaveBalance)
            .WithMany(x => x.ApplicationAllocations)
            .HasForeignKey(x => x.EmployeeLeaveBalanceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}