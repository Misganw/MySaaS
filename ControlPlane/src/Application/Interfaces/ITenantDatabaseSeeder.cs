namespace Application.Interfaces;

public interface ITenantDatabaseSeeder
{
    Task SeedAsync(
        string databaseName,
        Guid organizationId,
        CancellationToken cancellationToken = default
    );
}
