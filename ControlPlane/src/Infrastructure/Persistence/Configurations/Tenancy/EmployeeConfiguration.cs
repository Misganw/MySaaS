using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Tenancy.Configurations;

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("employees");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.EmployeeNumber).HasMaxLength(50).IsRequired();

        builder.HasIndex(x => x.EmployeeNumber).IsUnique();

        builder.Property(x => x.FirstName).HasMaxLength(100).IsRequired();

        builder.Property(x => x.MiddleName).HasMaxLength(100).IsRequired();

        builder.Property(x => x.LastName).HasMaxLength(100).IsRequired();

        builder.Property(x => x.WorkEmail).HasMaxLength(254);

        builder.Property(x => x.PhoneNumber).HasMaxLength(30);

        builder.Property(x => x.HireDate).IsRequired();

        builder.Property(x => x.EmploymentType).HasConversion<int>().IsRequired();

        builder.Property(x => x.Status).HasConversion<int>().IsRequired();

        builder.Property(x => x.DepartmentId).IsRequired();

        builder.Property(x => x.PositionId).IsRequired();

        builder.Property(x => x.CreatedAtUtc).IsRequired();

        builder.HasIndex(x => x.DepartmentId);
        builder.HasIndex(x => x.PositionId);
        builder.HasIndex(x => x.ManagerId);

        // Employee manager relationship.
        builder
            .HasOne(x => x.Manager)
            .WithMany(x => x.DirectReports)
            .HasForeignKey(x => x.ManagerId)
            .OnDelete(DeleteBehavior.Restrict);

        // One employee can have zero or one user account.
        // One user can be linked to zero or one employee.
        builder
            .HasOne(x => x.User)
            .WithOne()
            .HasForeignKey<Employee>(x => x.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => x.UserId).IsUnique();
    }
}
