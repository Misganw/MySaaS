using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations.Tenancy;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.UserId).IsRequired();

        builder.Property(x => x.TokenHash).HasMaxLength(500).IsRequired();

        builder.HasIndex(x => x.TokenHash).IsUnique();

        builder.Property(x => x.ExpiresAtUtc).IsRequired();

        builder.Property(x => x.CreatedAtUtc).IsRequired();

        builder.Property(x => x.RevokedAtUtc);

        builder.Property(x => x.ReplacedByTokenHash).HasMaxLength(500);

        builder.HasIndex(x => x.UserId);

        builder.HasIndex(x => new { x.UserId, x.ExpiresAtUtc });

        builder
            .HasOne(x => x.User)
            .WithMany(x => x.RefreshTokens)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // IsActive, IsExpired and IsRevoked are computed properties.
        // They are intentionally not mapped to database columns.
    }
}
