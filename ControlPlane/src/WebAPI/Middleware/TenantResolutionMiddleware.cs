using System.Security.Claims;
using Application.Interfaces;

namespace WebAPI.Middleware;

public sealed class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TenantResolutionMiddleware> _logger;

    public TenantResolutionMiddleware(
        RequestDelegate next,
        ILogger<TenantResolutionMiddleware> logger
    )
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ITenantResolver tenantResolver)
    {
        var endpoint = context.GetEndpoint();

        var requiresDiscovery =
            endpoint?.Metadata.GetMetadata<TenantDiscoveryRequiredAttribute>() is not null;

        var requiresAuthenticatedTenant =
            endpoint?.Metadata.GetMetadata<TenantRequiredAttribute>() is not null;

        if (!requiresDiscovery && !requiresAuthenticatedTenant)
        {
            await _next(context);
            return;
        }

        try
        {
            if (requiresDiscovery)
            {
                var tenantCode = context.Request.Headers["X-Tenant-Code"].FirstOrDefault();

                if (string.IsNullOrWhiteSpace(tenantCode))
                {
                    context.Response.StatusCode = 400;

                    await context.Response.WriteAsJsonAsync(
                        new { message = "X-Tenant-Code header is required." }
                    );

                    return;
                }

                await tenantResolver.ResolveByCodeAsync(tenantCode, context.RequestAborted);
            }
            else
            {
                if (context.User.Identity?.IsAuthenticated != true)
                {
                    context.Response.StatusCode = 401;
                    return;
                }

                var organizationClaim = context.User.FindFirst("organization_id")?.Value;

                if (!Guid.TryParse(organizationClaim, out var organizationId))
                {
                    context.Response.StatusCode = 403;
                    return;
                }

                await tenantResolver.ResolveAsync(organizationId, context.RequestAborted);
            }

            await _next(context);
        }
        catch (KeyNotFoundException)
        {
            context.Response.StatusCode = 404;
            await context.Response.WriteAsJsonAsync(new { message = "Tenant was not found." });
        }
        catch (InvalidOperationException ex)
        {
            context.Response.StatusCode = 403;
            await context.Response.WriteAsJsonAsync(new { message = ex.Message });
        }
    }
}
