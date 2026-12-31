using EmployeeManagement.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeManagement.Api.Data.Configurations;
public class AttendanceRequestConfiguration : IEntityTypeConfiguration<AttendanceRequest>
{
    public void Configure(EntityTypeBuilder<AttendanceRequest> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AttendanceDate).HasColumnType("date").IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Status).IsRequired();
        builder.Property(x => x.ReviewRemarks).HasMaxLength(500);
        builder.Property(x => x.AppliedAt).IsRequired();
        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Sessions)
            .WithOne(x => x.AttendanceRequest)
            .HasForeignKey(x => x.AttendanceRequestId)
            .OnDelete(DeleteBehavior.Cascade);
        // Only one pending request per employee per date.
        builder.HasIndex(x => new { x.EmployeeId, x.AttendanceDate }).IsUnique().HasFilter("\"Status\" = 1");
    }
}

public class AttendanceRequestSessionConfiguration : IEntityTypeConfiguration<AttendanceRequestSession>
{
    public void Configure(EntityTypeBuilder<AttendanceRequestSession> builder)
    {
        builder.ToTable("AttendanceRequestSessions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CheckInAt).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.CheckOutAt).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.EndReason);
        builder.HasIndex(x => new { x.AttendanceRequestId, x.SessionNumber }).IsUnique();
        builder.ToTable(table => {
            table.HasCheckConstraint(
                "CK_AttendanceRequestSession_CheckOutAfterCheckIn",
                "\"CheckOutAt\" > \"CheckInAt\""
            );
        });
    }
}