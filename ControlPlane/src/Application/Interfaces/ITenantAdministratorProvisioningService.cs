namespace Application.Interfaces;

public interface ITenantAdministratorProvisioningService
{
    Task ProvisionAsync(
        Guid organizationId,
        string email,
        string temporaryPassword,
        CancellationToken cancellationToken = default
    );
}
