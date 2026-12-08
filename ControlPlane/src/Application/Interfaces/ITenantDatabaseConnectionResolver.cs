namespace Application.Interfaces;

public interface ITenantDatabaseConnectionResolver
{
    Task<string> ResolveConnectionStringAsync(
        string databaseName,
        Guid organizationId,
        CancellationToken cancellationToken = default
    );
}
