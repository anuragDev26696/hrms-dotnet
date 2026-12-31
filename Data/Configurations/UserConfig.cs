using EmployeeManagement.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeManagement.Api.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> entity)
    {
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Name).IsRequired().HasMaxLength(100);
        entity.Property(x => x.Email).IsRequired().HasMaxLength(150);
        entity.HasIndex(x => x.Email).IsUnique();
        entity.Property(x => x.PasswordHash).IsRequired();
        entity.Property(x => x.PrimaryRoleId).IsRequired();
        entity.Property(x => x.CreatedAt).IsRequired();
        entity.Property(x => x.UpdatedAt).IsRequired();
        entity.Property(x => x.UpdatedBy).IsRequired();
        entity.HasOne(x => x.PrimaryRole)
            .WithMany(x => x.PrimaryUsers)
            .HasForeignKey(x => x.PrimaryRoleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}