using EmployeeManagement.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeManagement.Api.Data.Configurations;

public class LeaveApplicationConfig : IEntityTypeConfiguration<LeaveApplication>
{
    public void Configure(EntityTypeBuilder<LeaveApplication> entity)
    {
        entity.HasKey(x => x.Id);
        entity.Property(x => x.TotalDays).HasPrecision(8, 2);
        entity.Property(x => x.Reason).IsRequired().HasMaxLength(1000);
        entity.Property(x => x.Status).HasConversion<int>();
        entity.Property(x => x.HalfDayPeriod).HasConversion<int?>();
        entity.HasIndex(x => new { x.EmployeeId, x.StartDate, x.EndDate });
        entity.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.LeaveType)
            .WithMany(x => x.LeaveApplications)
            .HasForeignKey(x => x.LeaveTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}