namespace Application.Interfaces;

public interface ITenantDatabaseMigrator
{
    Task MigrateAsync(
        string databaseName,
        Guid organizationId,
        CancellationToken cancellationToken = default
    );
}
