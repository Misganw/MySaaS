using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class TenantDatabaseConfiguration : IEntityTypeConfiguration<TenantDatabase>
{
    public void Configure(EntityTypeBuilder<TenantDatabase> builder)
    {
        builder.ToTable("tenant_databases");

        builder.HasKey(td => td.Id);

        builder.Property(td => td.Id).ValueGeneratedNever();

        builder.Property(td => td.OrganizationId).IsRequired();

        builder.Property(td => td.DatabaseName).IsRequired().HasMaxLength(63);

        builder.HasIndex(td => td.DatabaseName).IsUnique();

        builder.Property(td => td.Status).IsRequired().HasConversion<int>();

        builder
            .Property(td => td.CreatedAtUtc)
            .IsRequired()
            .HasColumnType("timestamp with time zone");

        builder.Property(td => td.UpdatedAtUtc).HasColumnType("timestamp with time zone");

        builder.Property(td => td.ProvisionedAtUtc).HasColumnType("timestamp with time zone");

        builder.Property(td => td.FailureReason).HasMaxLength(1000);

        // One Organization has one TenantDatabase record.
        builder
            .HasOne(td => td.Organization)
            .WithOne(o => o.TenantDatabase)
            .HasForeignKey<TenantDatabase>(td => td.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        // An organization cannot have multiple tenant database records.
        builder.HasIndex(td => td.OrganizationId).IsUnique();
    }
}
