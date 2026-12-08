namespace Application.Interfaces;

public interface ITenantAdministratorProvisioner
{
    Task ProvisionAsync(
        string databaseName,
        Guid organizationId,
        string email,
        string temporaryPassword,
        CancellationToken cancellationToken = default
    );
}
