using EmployeeManagement.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeManagement.Api.Data.Configurations;

public class LeaveApprovalHistoryConfiguration : IEntityTypeConfiguration<LeaveApprovalHistory>
{
    public void Configure(EntityTypeBuilder<LeaveApprovalHistory> entity)
    {
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Action).HasConversion<int>();
        entity.Property(x => x.Remarks).HasMaxLength(500);
        entity.HasOne(x => x.LeaveApplication)
            .WithMany(x => x.ApprovalHistory)
            .HasForeignKey(x => x.LeaveApplicationId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.ActionByUser)
            .WithMany()
            .HasForeignKey(x => x.ActionBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}