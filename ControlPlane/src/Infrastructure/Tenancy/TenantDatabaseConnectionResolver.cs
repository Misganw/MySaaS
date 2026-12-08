using Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Infrastructure.Tenancy;

public sealed class TenantDatabaseConnectionResolver : ITenantDatabaseConnectionResolver
{
    private readonly IConfiguration _configuration;

    public TenantDatabaseConnectionResolver(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<string> ResolveConnectionStringAsync(
        string databaseName,
        Guid organizationId,
        CancellationToken cancellationToken = default
    )
    {
        if (organizationId == Guid.Empty)
            throw new InvalidOperationException("Invalid organization ID.");

        if (string.IsNullOrWhiteSpace(databaseName))
            throw new InvalidOperationException("Tenant database name is missing.");

        var adminConnectionString = _configuration.GetConnectionString("PostgresAdmin");

        if (string.IsNullOrWhiteSpace(adminConnectionString))
            throw new InvalidOperationException(
                "PostgresAdmin connection string is not configured."
            );

        var builder = new NpgsqlConnectionStringBuilder(adminConnectionString)
        {
            Database = databaseName,
        };

        var tenantConnectionString = builder.ConnectionString;

        // Verify that the physical database belongs to this organization.
        await using var connection = new NpgsqlConnection(tenantConnectionString);

        await connection.OpenAsync(cancellationToken);

        const string sql = """
            SELECT "OrganizationId"
            FROM public.tenant_info
            WHERE "Id" = 1;
            """;

        await using var command = new NpgsqlCommand(sql, connection);

        var result = await command.ExecuteScalarAsync(cancellationToken);

        if (result is not Guid actualOrganizationId)
        {
            throw new InvalidOperationException(
                "Tenant database ownership information is missing or invalid."
            );
        }

        if (actualOrganizationId != organizationId)
        {
            throw new InvalidOperationException("Tenant database ownership verification failed.");
        }

        return tenantConnectionString;
    }
}
