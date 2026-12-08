using Application.Interfaces;

namespace Infrastructure.Tenancy;

public sealed class TenantResolver : ITenantResolver
{
    private readonly ITenantDatabaseRepository _repository;
    private readonly ITenantDatabaseConnectionResolver _connectionResolver;
    private readonly ICurrentTenantSetter _currentTenantSetter;
    private readonly IOrganizationRepository _organizationRepository;

    public TenantResolver(
        ITenantDatabaseRepository repository,
        ITenantDatabaseConnectionResolver connectionResolver,
        ICurrentTenantSetter currentTenantSetter,
        IOrganizationRepository organizationRepository
    )
    {
        _repository = repository;
        _connectionResolver = connectionResolver;
        _currentTenantSetter = currentTenantSetter;
        _organizationRepository = organizationRepository;
    }

    public async Task ResolveAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default
    )
    {
        if (organizationId == Guid.Empty)
            throw new InvalidOperationException("A valid organization ID is required.");

        var tenantDatabase = await _repository.GetByOrganizationIdAsync(
            organizationId,
            cancellationToken
        );

        if (tenantDatabase is null)
            throw new KeyNotFoundException("Tenant database was not found.");

        if (tenantDatabase.Organization is null)
            throw new InvalidOperationException("Organization information is missing.");

        if (tenantDatabase.Organization.Status != Domain.Enums.OrganizationStatus.Active)
        {
            throw new InvalidOperationException("Organization is not active.");
        }

        if (tenantDatabase.Status != Domain.Enums.TenantDatabaseStatus.Active)
        {
            throw new InvalidOperationException("Tenant database is not active.");
        }

        var connectionString = await _connectionResolver.ResolveConnectionStringAsync(
            tenantDatabase.DatabaseName,
            organizationId,
            cancellationToken
        );

        _currentTenantSetter.SetTenant(
            organizationId,
            tenantDatabase.DatabaseName,
            connectionString
        );
    }

    // public async Task ResolveByCodeAsync(
    //     string organizationCode,
    //     CancellationToken cancellationToken = default
    // )
    // {
    //     if (string.IsNullOrWhiteSpace(organizationCode))
    //         throw new InvalidOperationException("Organization code is required.");

    //     var normalizedCode = organizationCode.Trim().ToUpperInvariant();

    //     var organization = await _organizationRepository.GetByCodeAsync(
    //         normalizedCode,
    //         cancellationToken
    //     );

    //     if (organization is null)
    //         throw new KeyNotFoundException("Organization was not found.");

    //     await ResolveAsync(organization.Id, cancellationToken);
    // }

    public async Task ResolveByCodeAsync(
        string organizationCode,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(organizationCode))
            throw new InvalidOperationException("Organization code is required.");

        var normalizedCode = organizationCode.Trim().ToUpperInvariant();

        var organization = await _organizationRepository.GetByCodeAsync(
            normalizedCode,
            cancellationToken
        );

        if (organization is null)
            throw new KeyNotFoundException("Organization was not found.");

        await ResolveAsync(organization.Id, cancellationToken);
    }
}
