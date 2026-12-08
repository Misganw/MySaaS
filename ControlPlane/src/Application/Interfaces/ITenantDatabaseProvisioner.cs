namespace Application.Interfaces;

public interface ITenantDatabaseProvisioner
{
    Task CreateDatabaseAsync(
        string databaseName,
        Guid organizationId,
        CancellationToken cancellationToken = default
    );

    Task AdoptExistingDatabaseAsync(
        string databaseName,
        Guid organizationId,
        CancellationToken cancellationToken = default
    );
}
