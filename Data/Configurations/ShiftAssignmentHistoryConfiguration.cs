using EmployeeManagement.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeManagement.Api.Data.Configurations;

public class EmployeeShiftAssignmentHistoryConfiguration: IEntityTypeConfiguration<ShiftAssignmentHistory>
{
    public void Configure(EntityTypeBuilder<ShiftAssignmentHistory> builder)
    {
        builder.ToTable("ShiftAssignmentHistories");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Source).HasConversion<int>().IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.Property(x => x.EffectiveFrom).HasColumnType("date").IsRequired();
        builder.Property(x => x.PreviousEffectiveTo).HasColumnType("date");
        builder.Property(x => x.NewEffectiveTo).HasColumnType("date");
        builder.Property(x => x.ChangedAt).IsRequired();

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ShiftAssignment)
            .WithMany()
            .HasForeignKey(x => x.ShiftAssignmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.PreviousShift)
            .WithMany()
            .HasForeignKey(x => x.PreviousShiftId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.NewShift)
            .WithMany()
            .HasForeignKey(x => x.NewShiftId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ShiftChangeRequest)
            .WithMany()
            .HasForeignKey(x => x.ShiftChangeRequestId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.EmployeeId, x.ChangedAt });
        builder.HasIndex(x => x.ShiftAssignmentId);
    }
}