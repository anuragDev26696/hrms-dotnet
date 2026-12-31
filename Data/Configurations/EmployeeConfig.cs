using EmployeeManagement.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeManagement.Api.Data.Configurations;

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> entity)
    {
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Name).IsRequired().HasMaxLength(100);
        entity.Property(x => x.Email).IsRequired().HasMaxLength(150);
        entity.Property(x => x.Mobile).IsRequired().HasMaxLength(20);
        entity.HasIndex(x => x.Email).IsUnique();
        entity.HasIndex(e => e.EmployeeId).IsUnique().HasFilter("\"EmployeeId\" IS NOT NULL").HasDatabaseName("IX_Employees_EmployeeId");
        entity.HasOne(x => x.PrimaryRole)
            .WithMany()
            .HasForeignKey(x => x.PrimaryRoleId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}