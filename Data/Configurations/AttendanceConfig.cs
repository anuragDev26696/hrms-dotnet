using EmployeeManagement.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeManagement.Api.Data.Configurations;

public class AttendanceConfiguration : IEntityTypeConfiguration<Attendance>
{
    public void Configure(EntityTypeBuilder<Attendance> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AttendanceDate).HasColumnType("date").IsRequired();
        builder.Property(x => x.Status).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(500);
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Sessions)
            .WithOne(x => x.Attendance)
            .HasForeignKey(x => x.AttendanceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.EmployeeId, x.AttendanceDate }).IsUnique();
    }
}

public class AttendanceSessionConfiguration : IEntityTypeConfiguration<AttendanceSession>
{
    public void Configure(EntityTypeBuilder<AttendanceSession> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CheckInAt).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.CheckOutAt).HasColumnType("timestamp with time zone");
        builder.Property(x => x.Source).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(500);
        builder.Property(x => x.IsSuperseded).HasDefaultValue(false);
        builder.Property(x => x.CreatedAt).IsRequired();
        // Active session numbers must be unique.
        builder.HasIndex(x => new { x.AttendanceId, x.SessionNumber }).IsUnique().HasFilter("\"IsSuperseded\" = FALSE");

        // Only one active open session per attendance record.
        builder.HasIndex(x => x.AttendanceId).IsUnique().HasFilter("\"CheckOutAt\" IS NULL AND \"IsSuperseded\" = FALSE");

        builder.ToTable(table => {
            table.HasCheckConstraint(
                "CK_AttendanceSession_CheckOutAfterCheckIn",
                "\"CheckOutAt\" IS NULL OR \"CheckOutAt\" > \"CheckInAt\"");
        });

        // Links a session to the correction request that created it.
        builder.HasOne(x => x.AttendanceRequest)
            .WithMany()
            .HasForeignKey(x => x.AttendanceRequestId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}