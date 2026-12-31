using EmployeeManagement.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeManagement.Api.Data.Configurations;

public class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> entity)
    {
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Name).IsRequired().HasMaxLength(100);
        entity.HasOne(x => x.ParentDepartment)
            .WithMany(x => x.SubDepartments)
            .HasForeignKey(x => x.ParentDepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class EmployeeDepartmentConfiguration : IEntityTypeConfiguration<EmployeeDepartment>
{
    public void Configure(EntityTypeBuilder<EmployeeDepartment> entity)
    {
        entity.HasKey(x => x.Id);
        entity.HasOne(x => x.Employee)
            .WithMany(x => x.EmployeeDepartments)
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(x => x.Department)
            .WithMany(x => x.EmployeeDepartments)
            .HasForeignKey(x => x.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(x => x.SubDepartment)
            .WithMany()
            .HasForeignKey(x => x.SubDepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasIndex(x => new {
            x.EmployeeId,
            x.DepartmentId,
            x.SubDepartmentId
        }).IsUnique();
    }
}