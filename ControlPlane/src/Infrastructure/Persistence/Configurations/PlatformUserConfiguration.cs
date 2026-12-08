using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class PlatformUserConfiguration : IEntityTypeConfiguration<PlatformUser>
{
    public void Configure(EntityTypeBuilder<PlatformUser> builder)
    {
        builder.ToTable("platform_users");

        builder.HasKey(u => u.Id);

        builder.Property(u => u.Id).ValueGeneratedNever();

        builder.Property(u => u.FullName).IsRequired().HasMaxLength(150);

        builder.Property(u => u.Email).IsRequired().HasMaxLength(254);

        builder.HasIndex(u => u.Email).IsUnique();

        builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(500);

        builder.Property(u => u.Role).IsRequired().HasConversion<int>();

        builder.Property(u => u.Status).IsRequired().HasConversion<int>();

        builder.Property(u => u.IsEmailVerified).IsRequired();

        builder
            .Property(u => u.CreatedAtUtc)
            .IsRequired()
            .HasColumnType("timestamp with time zone");

        builder.Property(u => u.UpdatedAtUtc).HasColumnType("timestamp with time zone");

        builder.Property(u => u.LastLoginAtUtc).HasColumnType("timestamp with time zone");
    }
}
