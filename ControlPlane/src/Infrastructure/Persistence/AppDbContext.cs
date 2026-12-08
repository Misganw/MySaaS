using Domain.Entities;
using Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options) { }

    // Database tables
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<TenantDatabase> TenantDatabases => Set<TenantDatabase>();

    public DbSet<PlatformUser> PlatformUsers => Set<PlatformUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply entity configurations
        modelBuilder.ApplyConfiguration(new OrganizationConfiguration());
        modelBuilder.ApplyConfiguration(new TenantDatabaseConfiguration());
        modelBuilder.ApplyConfiguration(new PlatformUserConfiguration());
    }
}
