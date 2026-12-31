using EmployeeManagement.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeManagement.Api.Data.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> entity)
    {
        entity.ToTable("AuditLogs");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Action).IsRequired().HasMaxLength(50);
        entity.Property(x => x.EntityName).IsRequired().HasMaxLength(100);
        entity.Property(x => x.EntityId).IsRequired();
        entity.Property(x => x.OldValues).HasColumnType("jsonb");
        entity.Property(x => x.NewValues).HasColumnType("jsonb");
        entity.Property(x => x.CreatedAt).IsRequired();
        entity.HasIndex(x => x.UserId);
        entity.HasIndex(x => new { x.EntityName, x.EntityId });
    }
}