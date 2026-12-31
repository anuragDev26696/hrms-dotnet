using EmployeeManagement.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeManagement.Api.Data.Configurations;

public class LeavePolicyConfiguration : IEntityTypeConfiguration<LeavePolicy>
{
    public void Configure(EntityTypeBuilder<LeavePolicy> entity)
    {
        entity.HasKey(x => x.Id);
        entity.Property(x => x.AnnualAllocation).HasPrecision(8, 2);
        entity.Property(x => x.MaxCarryForwardDays).HasPrecision(8, 2);
        entity.HasIndex(x => new{
            x.LeaveTypeId,
            x.Year
        }).IsUnique();

        entity.HasOne(x => x.LeaveType)
            .WithMany(x => x.LeavePolicies)
            .HasForeignKey(x => x.LeaveTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.ToTable(t => {
            t.HasCheckConstraint("CK_LeavePolicies_Year", "\"Year\" BETWEEN 1900 AND 2100");
            t.HasCheckConstraint("CK_LeavePolicies_AnnualAllocation", "\"AnnualAllocation\" >= 0");
            t.HasCheckConstraint("CK_LeavePolicies_MaxCarryForwardDays", "\"MaxCarryForwardDays\" >= 0");
            t.HasCheckConstraint("CK_LeavePolicies_CarryForward", "\"AllowCarryForward\" = TRUE OR \"MaxCarryForwardDays\" = 0");
        });
    }
}