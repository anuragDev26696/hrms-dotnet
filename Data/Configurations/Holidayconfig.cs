using EmployeeManagement.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeManagement.Api.Data.Configurations;

public class HolidayConfiguration : IEntityTypeConfiguration<Holiday>
{
    public void Configure(EntityTypeBuilder<Holiday> entity)
    {
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Name).IsRequired().HasMaxLength(150);
        entity.Property(x => x.Description).HasMaxLength(500);
        entity.HasIndex(x => x.Date).IsUnique().HasFilter("\"IsActive\" = TRUE AND \"IsDeleted\" = FALSE");
    }
}