using Domain.Payroll.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Payroll.DataAccess.Configuration;

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employees");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(e => e.Position)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(e => e.Salary)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(e => e.CreatedAt)
            .IsRequired();
    }
}
