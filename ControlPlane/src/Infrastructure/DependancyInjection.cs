using Application.Interfaces;
using Application.Services;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Repositories;
using Infrastructure.Persistence.Transactions;
using Infrastructure.Security;
using Infrastructure.Tenancy;
using Infrastructure.Tenancy.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var connectionString = configuration.GetConnectionString("ControlDb");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ControlDB connection string is not configured.");
        }

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        // Register organization repository
        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        // Register Tenant database meta data repository
        services.AddScoped<ITenantDatabaseRepository, TenantDatabaseRepository>();
        // Register organization and Tenat databse meta data at the same time
        services.AddScoped<ITransactionManager, EfTransactionManager>();
        // Register the actual tenat database repository
        services.AddScoped<ITenantDatabaseProvisioner, TenantDatabaseProvisioner>();
        services.AddScoped<IPasswordHashingService, PasswordHashingService>();

        services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
        services.AddScoped<IPlatformUserRepository, PlatformUserRepository>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        // services.AddScoped<IPlatformAuthenticationService, PlatformAuthenticationService>();

        services.AddScoped<ITenantDatabaseConnectionResolver, TenantDatabaseConnectionResolver>();

        // services.AddScoped<ITenantProvisioningService, TenantProvisioningService>();
        services.AddScoped<ITenantDatabaseMigrator, TenantDatabaseMigrator>();

        services.AddScoped<CurrentTenant>();

        services.AddScoped<ICurrentTenant>(provider =>
            provider.GetRequiredService<CurrentTenant>()
        );

        services.AddScoped<ICurrentTenantSetter>(provider =>
            provider.GetRequiredService<CurrentTenant>()
        );

        services.AddScoped<ITenantResolver, TenantResolver>();

        services.AddDbContext<TenantDbContext>(
            (serviceProvider, options) =>
            {
                var currentTenant = serviceProvider.GetRequiredService<ICurrentTenant>();

                if (
                    !currentTenant.IsResolved
                    || string.IsNullOrWhiteSpace(currentTenant.ConnectionString)
                )
                {
                    throw new InvalidOperationException(
                        "Tenant context cannot be created before tenant resolution."
                    );
                }

                options.UseNpgsql(currentTenant.ConnectionString);
            }
        );

        services.AddScoped<ITenantUserRepository, TenantUserRepository>();

        services.AddScoped<ITenantPasswordVerifier, TenantPasswordVerifier>();

        services.AddScoped<ITenantTokenGenerator, TenantJwtTokenGenerator>();

        services.Configure<TenantJwtOptions>(configuration.GetSection("TenantJwt"));

        services.AddScoped<ITenantAdministratorProvisioner, TenantAdministratorProvisioner>();

        services.AddScoped<
            ITenantAdministratorProvisioningService,
            TenantAdministratorProvisioningService
        >();

        services.AddScoped<ITenantDatabaseSeeder, TenantDatabaseSeeder>();
        return services;
    }
}
