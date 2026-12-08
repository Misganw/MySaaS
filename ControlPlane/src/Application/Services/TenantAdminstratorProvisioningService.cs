using Application.Interfaces;
using Domain.Enums;

namespace Application.Services;

public sealed class TenantAdministratorProvisioningService : ITenantAdministratorProvisioningService
{
    private readonly ITenantDatabaseRepository _tenantDatabaseRepository;
    private readonly ITenantAdministratorProvisioner _administratorProvisioner;

    public TenantAdministratorProvisioningService(
        ITenantDatabaseRepository tenantDatabaseRepository,
        ITenantAdministratorProvisioner administratorProvisioner
    )
    {
        _tenantDatabaseRepository = tenantDatabaseRepository;
        _administratorProvisioner = administratorProvisioner;
    }

    public async Task ProvisionAsync(
        Guid organizationId,
        string email,
        string temporaryPassword,
        CancellationToken cancellationToken = default
    )
    {
        if (organizationId == Guid.Empty)
            throw new ArgumentException("Organization ID is required.");

        var tenantDatabase = await _tenantDatabaseRepository.GetByOrganizationIdAsync(
            organizationId,
            cancellationToken
        );

        if (tenantDatabase is null)
        {
            throw new KeyNotFoundException(
                "No tenant database is registered for this organization."
            );
        }

        if (tenantDatabase.Status != TenantDatabaseStatus.Active)
        {
            throw new InvalidOperationException(
                "The tenant database must be active before its administrator can be provisioned."
            );
        }

        await _administratorProvisioner.ProvisionAsync(
            tenantDatabase.DatabaseName,
            tenantDatabase.OrganizationId,
            email,
            temporaryPassword,
            cancellationToken
        );
    }
}
