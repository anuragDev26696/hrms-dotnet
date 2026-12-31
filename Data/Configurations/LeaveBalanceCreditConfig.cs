using EmployeeManagement.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeManagement.Api.Data.Configurations;

public class LeaveBalanceCreditConfiguration : IEntityTypeConfiguration<LeaveBalanceCredit>
{
    public void Configure(EntityTypeBuilder<LeaveBalanceCredit> entity)
    {
        entity.HasKey(x => x.Id);
        entity.Property(x => x.CreditedDays).HasPrecision(8, 2);
        entity.Property(x => x.Remarks).HasMaxLength(500);
        entity.HasOne(x => x.LeaveBalance)
            .WithMany(x => x.Credits)
            .HasForeignKey(x => x.LeaveBalanceId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(x => x.LeavePolicy)
            .WithMany()
            .HasForeignKey(x => x.LeavePolicyId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasIndex(x => new {
            x.LeaveBalanceId,
            x.Year,
            x.Month
        }).IsUnique();

        entity.ToTable(t => {
            t.HasCheckConstraint("CK_LeaveBalanceCredits_Month", "\"Month\" BETWEEN 0 AND 12");
            t.HasCheckConstraint("CK_LeaveBalanceCredits_CreditedDays", "\"CreditedDays\" > 0");
        });
    }
}