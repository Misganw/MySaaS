using Application.Interfaces;
using Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Infrastructure.Tenancy;

public class TenantDatabaseMigrator : ITenantDatabaseMigrator
{
    private readonly string _adminConnectionString;

    public TenantDatabaseMigrator(IConfiguration configuration)
    {
        _adminConnectionString = configuration.GetConnectionString("PostgresAdmin")
            ?? throw new InvalidOperationException(
                "PostgresAdmin connection string is not configured."
            );
    }

    public async Task MigrateAsync(
        string databaseName,
        Guid organizationId,
        CancellationToken cancellationToken = default
    )
    {
        ValidateDatabaseName(databaseName);

        if (organizationId == Guid.Empty)
        {
            throw new ArgumentException("Organization ID cannot be empty.", nameof(organizationId));
        }

        // Build the connection string for the specific tenant database.
        var tenantConnectionStringBuilder = new NpgsqlConnectionStringBuilder(
            _adminConnectionString
        )
        {
            Database = databaseName,
        };

        var tenantConnectionString = tenantConnectionStringBuilder.ConnectionString;

        // Keep the advisory lock for the entire migration operation.
        // This prevents two provisioning processes from migrating
        // the same tenant database simultaneously.
        await using var lockConnection = new NpgsqlConnection(_adminConnectionString);

        await lockConnection.OpenAsync(cancellationToken);

        const string lockSql = """
            SELECT pg_advisory_lock(hashtextextended(@databaseName, 0));
            """;

        await using (var lockCommand = new NpgsqlCommand(lockSql, lockConnection))
        {
            lockCommand.Parameters.AddWithValue("databaseName", databaseName);

            await lockCommand.ExecuteScalarAsync(cancellationToken);
        }

        // Verify tenant ownership before applying migrations.
        await VerifyTenantOwnershipAsync(tenantConnectionString, organizationId, cancellationToken);

        await EnsureSafeToMigrateAsync(tenantConnectionString, cancellationToken);

        // Configure TenantDbContext for this organization's database.
        var options = new DbContextOptionsBuilder<TenantDbContext>()
            .UseNpgsql(tenantConnectionString)
            .Options;

        await using var context = new TenantDbContext(options);
        // Apply all pending migrations.
        await context.Database.MigrateAsync(cancellationToken);
    }

    private static async Task VerifyTenantOwnershipAsync(
        string connectionString,
        Guid expectedOrganizationId,
        CancellationToken cancellationToken
    )
    {
        await using var connection = new NpgsqlConnection(connectionString);

        await connection.OpenAsync(cancellationToken);

        const string ownerSql = """
            SELECT "OrganizationId"
            FROM public.tenant_info
            WHERE "Id" = 1;
            """;

        await using var command = new NpgsqlCommand(ownerSql, connection);

        var result = await command.ExecuteScalarAsync(cancellationToken);

        if (result is not Guid actualOrganizationId)
        {
            throw new InvalidOperationException(
                "Tenant identity is missing or invalid. Migration has been rejected."
            );
        }

        if (actualOrganizationId != expectedOrganizationId)
        {
            throw new InvalidOperationException(
                "Tenant database ownership verification failed. " + "Migration has been rejected."
            );
        }
    }

    private static void ValidateDatabaseName(string databaseName)
    {
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new ArgumentException("Database name is required.", nameof(databaseName));
        }

        if (
            databaseName.Length > 63
            || databaseName.Any(c =>
                !((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_')
            )
        )
        {
            throw new ArgumentException("Invalid PostgreSQL database name.", nameof(databaseName));
        }
    }

    private async Task EnsureSafeToMigrateAsync(
        string connectionString,
        CancellationToken cancellationToken
    )
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        // STEP 1: Check whether the EF migration history table exists.
        const string historyTableExistsSql = """
            SELECT to_regclass('public."__EFMigrationsHistory"') IS NOT NULL;
            """;

        await using var existsCommand = new NpgsqlCommand(historyTableExistsSql, connection);

        var historyTableExists = (bool)(
            await existsCommand.ExecuteScalarAsync(cancellationToken) ?? false
        );

        var hasAppliedMigrations = false;

        // STEP 2: Only query the history table if it actually exists.
        if (historyTableExists)
        {
            const string appliedMigrationsSql = """
                SELECT EXISTS (
                    SELECT 1
                    FROM public."__EFMigrationsHistory"
                );
                """;

            await using var migrationsCommand = new NpgsqlCommand(appliedMigrationsSql, connection);

            hasAppliedMigrations = (bool)(
                await migrationsCommand.ExecuteScalarAsync(cancellationToken) ?? false
            );
        }

        // STEP 3: Existing migration history means EF can handle pending migrations.
        if (hasAppliedMigrations)
        {
            return;
        }

        // STEP 4: No applied migrations. Check for existing business tables.
        const string businessTablesSql = """
            SELECT COUNT(*)
            FROM information_schema.tables
            WHERE table_schema = 'public'
              AND table_type = 'BASE TABLE'
              AND table_name NOT IN (
                  'tenant_info',
                  '__EFMigrationsHistory'
              );
            """;

        await using var tablesCommand = new NpgsqlCommand(businessTablesSql, connection);

        var businessTableCount = Convert.ToInt32(
            await tablesCommand.ExecuteScalarAsync(cancellationToken)
        );

        // STEP 5: Never blindly migrate a database containing legacy tables.
        if (businessTableCount > 0)
        {
            throw new InvalidOperationException(
                "This tenant database contains existing business tables "
                    + "but has no applied EF Core migration history. "
                    + "Automatic migration was stopped to protect existing data. "
                    + "Inspect the database schema and establish a migration baseline first."
            );
        }

        // No migration history and no business tables:
        // safe for the initial migration to run.
    }
}
