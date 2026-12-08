using Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Infrastructure.Tenancy;

public class TenantDatabaseProvisioner : ITenantDatabaseProvisioner
{
    private readonly string _adminConnectionString;

    public TenantDatabaseProvisioner(IConfiguration configuration)
    {
        _adminConnectionString = configuration.GetConnectionString("PostgresAdmin")
            ?? throw new InvalidOperationException(
                "PostgresAdmin connection string is not configured."
            );
    }

    public async Task CreateDatabaseAsync(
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

        await using var adminConnection = new NpgsqlConnection(_adminConnectionString);

        await adminConnection.OpenAsync(cancellationToken);

        // Serialize provisioning attempts for this database name.
        const string lockSql = """
            SELECT pg_advisory_lock(hashtextextended(@databaseName, 0));
            """;

        await using (var lockCommand = new NpgsqlCommand(lockSql, adminConnection))
        {
            lockCommand.Parameters.AddWithValue("databaseName", databaseName);

            await lockCommand.ExecuteScalarAsync(cancellationToken);
        }

        // Check whether the physical database already exists.
        const string existsSql = """
            SELECT EXISTS (
                SELECT 1
                FROM pg_database
                WHERE datname = @databaseName
            );
            """;

        bool databaseExists;

        await using (var existsCommand = new NpgsqlCommand(existsSql, adminConnection))
        {
            existsCommand.Parameters.AddWithValue("databaseName", databaseName);

            databaseExists = (bool)(
                await existsCommand.ExecuteScalarAsync(cancellationToken) ?? false
            );
        }

        if (databaseExists)
        {
            // An existing database must prove its ownership.
            await VerifyDatabaseOwnershipAsync(databaseName, organizationId, cancellationToken);

            return;
        }

        // Create a new physical database.
        var commandBuilder = new NpgsqlCommandBuilder();
        var quotedDatabaseName = commandBuilder.QuoteIdentifier(databaseName);

        var createSql = $"CREATE DATABASE {quotedDatabaseName};";

        await using (var createCommand = new NpgsqlCommand(createSql, adminConnection))
        {
            await createCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        // Record the owner inside the newly created database.
        await InitializeTenantIdentityAsync(databaseName, organizationId, cancellationToken);
    }

    private async Task InitializeTenantIdentityAsync(
        string databaseName,
        Guid organizationId,
        CancellationToken cancellationToken
    )
    {
        var connectionStringBuilder = new NpgsqlConnectionStringBuilder(_adminConnectionString)
        {
            Database = databaseName,
        };

        await using var tenantConnection = new NpgsqlConnection(
            connectionStringBuilder.ConnectionString
        );

        await tenantConnection.OpenAsync(cancellationToken);

        await using var transaction = await tenantConnection.BeginTransactionAsync(
            cancellationToken
        );

        const string createTableSql = """
            CREATE TABLE public.tenant_info
            (
                "Id" smallint PRIMARY KEY CHECK ("Id" = 1),
                "OrganizationId" uuid NOT NULL UNIQUE,
                "CreatedAtUtc" timestamp with time zone NOT NULL
                    DEFAULT CURRENT_TIMESTAMP
            );
            """;

        await using (
            var createTableCommand = new NpgsqlCommand(
                createTableSql,
                tenantConnection,
                transaction
            )
        )
        {
            await createTableCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        const string insertSql = """
            INSERT INTO public.tenant_info ("Id", "OrganizationId")
            VALUES (1, @organizationId);
            """;

        await using (
            var insertCommand = new NpgsqlCommand(insertSql, tenantConnection, transaction)
        )
        {
            insertCommand.Parameters.AddWithValue("organizationId", organizationId);

            await insertCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private async Task VerifyDatabaseOwnershipAsync(
        string databaseName,
        Guid expectedOrganizationId,
        CancellationToken cancellationToken
    )
    {
        var connectionStringBuilder = new NpgsqlConnectionStringBuilder(_adminConnectionString)
        {
            Database = databaseName,
        };

        await using var tenantConnection = new NpgsqlConnection(
            connectionStringBuilder.ConnectionString
        );

        await tenantConnection.OpenAsync(cancellationToken);

        const string tableExistsSql = """
            SELECT to_regclass('public.tenant_info') IS NOT NULL;
            """;

        await using (var tableCommand = new NpgsqlCommand(tableExistsSql, tenantConnection))
        {
            var tableExists = (bool)(
                await tableCommand.ExecuteScalarAsync(cancellationToken) ?? false
            );

            if (!tableExists)
            {
                throw new InvalidOperationException(
                    $"Database '{databaseName}' already exists but has no tenant identity record. "
                        + "Ownership cannot be verified. Manual investigation is required."
                );
            }
        }

        const string ownerSql = """
            SELECT "OrganizationId"
            FROM public.tenant_info
            WHERE "Id" = 1;
            """;

        await using var ownerCommand = new NpgsqlCommand(ownerSql, tenantConnection);

        var ownerResult = await ownerCommand.ExecuteScalarAsync(cancellationToken);

        if (ownerResult is not Guid actualOrganizationId)
        {
            throw new InvalidOperationException(
                $"Database '{databaseName}' has an invalid tenant identity record."
            );
        }

        if (actualOrganizationId != expectedOrganizationId)
        {
            throw new InvalidOperationException(
                $"Database '{databaseName}' belongs to a different organization. "
                    + "Provisioning has been rejected."
            );
        }
    }


public async Task AdoptExistingDatabaseAsync(
    string databaseName,
    Guid organizationId,
    CancellationToken cancellationToken = default
)
{
    ValidateDatabaseName(databaseName);

    if (organizationId == Guid.Empty)
    {
        throw new ArgumentException(
            "Organization ID cannot be empty.",
            nameof(organizationId)
        );
    }

    await using var adminConnection =
        new NpgsqlConnection(_adminConnectionString);

    await adminConnection.OpenAsync(cancellationToken);

    // Serialize adoption and provisioning operations for this database.
    const string lockSql = """
        SELECT pg_advisory_lock(hashtextextended(@databaseName, 0));
        """;

    await using (var lockCommand =
        new NpgsqlCommand(lockSql, adminConnection))
    {
        lockCommand.Parameters.AddWithValue("databaseName", databaseName);
        await lockCommand.ExecuteScalarAsync(cancellationToken);
    }

    // Adoption must never create a missing physical database.
    const string existsSql = """
        SELECT EXISTS (
            SELECT 1
            FROM pg_database
            WHERE datname = @databaseName
        );
        """;

    await using (var existsCommand =
        new NpgsqlCommand(existsSql, adminConnection))
    {
        existsCommand.Parameters.AddWithValue("databaseName", databaseName);

        var exists = (bool)(
            await existsCommand.ExecuteScalarAsync(cancellationToken)
            ?? false
        );

        if (!exists)
        {
            throw new InvalidOperationException(
                $"Cannot adopt '{databaseName}' because the physical database does not exist."
            );
        }
    }

    var builder = new NpgsqlConnectionStringBuilder(_adminConnectionString)
    {
        Database = databaseName
    };

    await using var tenantConnection =
        new NpgsqlConnection(builder.ConnectionString);

    await tenantConnection.OpenAsync(cancellationToken);

    const string tableExistsSql = """
        SELECT to_regclass('public.tenant_info') IS NOT NULL;
        """;

    bool identityTableExists;

    await using (var tableCommand =
        new NpgsqlCommand(tableExistsSql, tenantConnection))
    {
        identityTableExists = (bool)(
            await tableCommand.ExecuteScalarAsync(cancellationToken)
            ?? false
        );
    }

    if (!identityTableExists)
    {
        await using var transaction =
            await tenantConnection.BeginTransactionAsync(cancellationToken);

        const string createTableSql = """
            CREATE TABLE public.tenant_info
            (
                "Id" smallint PRIMARY KEY CHECK ("Id" = 1),
                "OrganizationId" uuid NOT NULL UNIQUE,
                "CreatedAtUtc" timestamp with time zone NOT NULL
                    DEFAULT CURRENT_TIMESTAMP
            );
            """;

        await using (var createCommand =
            new NpgsqlCommand(
                createTableSql,
                tenantConnection,
                transaction
            ))
        {
            await createCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        const string insertSql = """
            INSERT INTO public.tenant_info ("Id", "OrganizationId")
            VALUES (1, @organizationId);
            """;

        await using (var insertCommand =
            new NpgsqlCommand(
                insertSql,
                tenantConnection,
                transaction
            ))
        {
            insertCommand.Parameters.AddWithValue(
                "organizationId",
                organizationId
            );

            await insertCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return;
    }

    // An existing identity table must already have a valid identity.
    // Never silently claim or overwrite an existing identity.
    const string ownerSql = """
        SELECT "OrganizationId"
        FROM public.tenant_info
        WHERE "Id" = 1;
        """;

    await using var ownerCommand =
        new NpgsqlCommand(ownerSql, tenantConnection);

    var ownerResult =
        await ownerCommand.ExecuteScalarAsync(cancellationToken);

    if (ownerResult is not Guid actualOrganizationId)
    {
        throw new InvalidOperationException(
            $"Database '{databaseName}' has an identity table but no valid owner record. " +
            "Manual investigation is required."
        );
    }

    if (actualOrganizationId != organizationId)
    {
        throw new InvalidOperationException(
            $"Database '{databaseName}' already belongs to another organization. " +
            "Adoption has been rejected."
        );
    }

    // Same owner: adoption is already complete.
}


    private static void ValidateDatabaseName(string databaseName)
    {
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new ArgumentException("Database name is required.", nameof(databaseName));
        }

        if (
            databaseName.Length > 63
            || databaseName.Any(character =>
                !(
                    (character >= 'a' && character <= 'z')
                    || (character >= '0' && character <= '9')
                    || character == '_'
                )
            )
        )
        {
            throw new ArgumentException("Invalid PostgreSQL database name.", nameof(databaseName));
        }
    }
}
