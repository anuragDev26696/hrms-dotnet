using EmployeeManagement.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeManagement.Api.Data.Configurations;

public class LeaveBalanceConfiguration : IEntityTypeConfiguration<LeaveBalance>
{
    public void Configure(EntityTypeBuilder<LeaveBalance> entity)
    {
        entity.HasKey(x => x.Id);
        entity.Property(x => x.AllocatedDays).HasPrecision(8, 2);
        entity.Property(x => x.CarriedForwardDays).HasPrecision(8, 2);
        entity.Property(x => x.UsedDays).HasPrecision(8, 2);
        entity.Property(x => x.PendingDays).HasPrecision(8, 2);
        entity.HasIndex(x => new {
            x.EmployeeId,
            x.LeaveTypeId,
            x.Year
        }).IsUnique();

        entity.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.LeaveType)
            .WithMany(x => x.LeaveBalances)
            .HasForeignKey(x => x.LeaveTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.Ignore(x => x.AvailableDays);
    }
}