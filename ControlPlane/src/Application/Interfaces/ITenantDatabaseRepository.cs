using Domain.Entities;

namespace Application.Interfaces;

public interface ITenantDatabaseRepository
{
    Task<bool> ExistsByOrganizationIdAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default
    );

    Task<bool> ExistsByDatabaseNameAsync(
        string databaseName,
        CancellationToken cancellationToken = default
    );

    Task AddAsync(TenantDatabase tenantDatabase, CancellationToken cancellationToken = default);

    Task<TenantDatabase?> GetByOrganizationIdAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default
    );

    Task<List<TenantDatabase>> GetPendingAsync(
        int batchSize,
        CancellationToken cancellationToken = default
    );

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
