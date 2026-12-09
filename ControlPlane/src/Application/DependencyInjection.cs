using Application.Interfaces;
using Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Register application services, MediatR, FluentValidation, etc.
        services.AddScoped<IOrganizationService, OrganizationService>();
        services.AddScoped<ITenantDatabaseService, TenantDatabaseService>();
        services.AddScoped<ITenantProvisioningService, TenantProvisioningService>();

        services.AddScoped<ITenantAuthenticationService, TenantAuthenticationService>();
        services.AddScoped<IPlatformAuthenticationService, PlatformAuthenticationService>();
        return services;
    }
}
