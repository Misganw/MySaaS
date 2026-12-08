namespace Application.Interfaces;

public interface ITenantProvisioningService
{
    Task ProcessPendingAsync(CancellationToken cancellationToken = default);

    Task AdoptExistingDatabaseAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default
    );

    Task UpgradeExistingDatabaseAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default
    );
}
