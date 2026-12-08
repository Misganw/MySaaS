using System.Linq;
using Application.DTOs.Organization;
using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;

namespace Application.Services;

public class OrganizationService : IOrganizationService
{
    private readonly IOrganizationRepository _repository;
    private readonly ITenantDatabaseService _tenantDatabaseService;
    private readonly ITransactionManager _transactionManager;
    private readonly ITenantDatabaseRepository _tenantDatabaseRepository;

    public OrganizationService(
        IOrganizationRepository repository,
        ITenantDatabaseService tenantDatabaseService,
        ITransactionManager transactionManager,
        ITenantDatabaseRepository tenantDatabaseRepository
    )
    {
        _repository = repository;
        _tenantDatabaseService = tenantDatabaseService;
        _transactionManager = transactionManager;
        _tenantDatabaseRepository = tenantDatabaseRepository;
    }

    public async Task<OrganizationResponse> RegisterAsync(
        RegisterOrganizationRequest request,
        CancellationToken cancellationToken = default
    )
    {
        return await _transactionManager.ExecuteInTransactionAsync(
            async transactionToken =>
            {
                // 1. Normalize organization code.
                var code = request.Code.Trim().ToUpperInvariant();

                // 2. Check for duplicate organization code.
                var exists = await _repository.ExistsByCodeAsync(code, transactionToken);

                if (exists)
                {
                    throw new InvalidOperationException(
                        $"Organization code '{code}' already exists."
                    );
                }

                // 3. Create organization.
                var organization = new Organization(
                    request.Name,
                    code,
                    request.ContactEmail,
                    request.CountryCode,
                    request.ContactPhone
                );

                // 4. Save organization.
                await _repository.AddAsync(organization, transactionToken);

                // 5. Create and save tenant metadata.
                await _tenantDatabaseService.CreatePendingAsync(organization, transactionToken);

                // 6. Prepare response.
                return new OrganizationResponse
                {
                    Id = organization.Id,
                    Name = organization.Name,
                    Code = organization.Code,
                    ContactEmail = organization.ContactEmail,
                    ContactPhone = organization.ContactPhone,
                    CountryCode = organization.CountryCode,
                    Status = organization.Status,
                    CreatedAtUtc = organization.CreatedAtUtc,
                };
            },
            cancellationToken
        );
    }

    public async Task<TenantDatabase> CreateTenantDatabaseMetadataAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default
    )
    {
        var organization = await _repository.GetByIdAsync(organizationId, cancellationToken);

        if (organization is null)
        {
            throw new KeyNotFoundException($"Organization '{organizationId}' was not found.");
        }

        return await _tenantDatabaseService.CreatePendingAsync(organization, cancellationToken);
    }

    public async Task<IReadOnlyList<OrganizationListItemResponse>> GetAllAsync(
        CancellationToken cancellationToken = default
    )
    {
        var organizations = await _repository.GetAllAsync(cancellationToken);

        return organizations
            .Select(organization => new OrganizationListItemResponse
            {
                Id = organization.Id,
                Name = organization.Name,
                Code = organization.Code,
                ContactEmail = organization.ContactEmail,
                ContactPhone = organization.ContactPhone,
                CountryCode = organization.CountryCode,
                Status = organization.Status,
                CreatedAtUtc = organization.CreatedAtUtc,

                TenantDatabaseName = organization.TenantDatabase?.DatabaseName,
                TenantDatabaseStatus = organization.TenantDatabase?.Status,
                TenantDatabaseCreatedAtUtc = organization.TenantDatabase?.CreatedAtUtc,
                TenantDatabaseProvisionedAtUtc = organization.TenantDatabase?.ProvisionedAtUtc,
            })
            .ToList();
    }

    public async Task<OrganizationDetailsResponse?> GetByIdAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default
    )
    {
        var organization = await _repository.GetByIdAsync(organizationId, cancellationToken);

        if (organization is null)
        {
            return null;
        }

        var tenantDatabase = organization.TenantDatabase;

        return new OrganizationDetailsResponse
        {
            Id = organization.Id,
            Name = organization.Name,
            Code = organization.Code,
            ContactEmail = organization.ContactEmail,
            ContactPhone = organization.ContactPhone,
            CountryCode = organization.CountryCode,
            Status = organization.Status,
            CreatedAtUtc = organization.CreatedAtUtc,
            UpdatedAtUtc = organization.UpdatedAtUtc,

            TenantDatabaseId = tenantDatabase?.Id,
            TenantDatabaseName = tenantDatabase?.DatabaseName,
            TenantDatabaseStatus = tenantDatabase?.Status,
            TenantDatabaseFailureReason = tenantDatabase?.FailureReason,
            TenantDatabaseCreatedAtUtc = tenantDatabase?.CreatedAtUtc,
            TenantDatabaseUpdatedAtUtc = tenantDatabase?.UpdatedAtUtc,
            TenantDatabaseProvisionedAtUtc = tenantDatabase?.ProvisionedAtUtc,
        };
    }

    public async Task UpdateStatusAsync(
        Guid organizationId,
        UpdateOrganizationStatusRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var organization = await _repository.GetByIdAsync(organizationId, cancellationToken);

        if (organization is null)
        {
            throw new KeyNotFoundException($"Organization '{organizationId}' was not found.");
        }

        // Only Active and Suspended can be manually assigned.
        if (
            request.Status != OrganizationStatus.Active
            && request.Status != OrganizationStatus.Suspended
        )
        {
            throw new InvalidOperationException(
                "You can only activate or suspend an organization."
            );
        }

        // An organization can only be activated when its tenant database is active.
        if (request.Status == OrganizationStatus.Active)
        {
            if (
                organization.TenantDatabase is null
                || organization.TenantDatabase.Status != TenantDatabaseStatus.Active
            )
            {
                throw new InvalidOperationException(
                    "The organization cannot be activated because its tenant database is not active."
                );
            }
        }

        organization.UpdateStatus(request.Status);

        await _repository.UpdateAsync(organization, cancellationToken);
    }

    public async Task RetryProvisioningAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default
    )
    {
        // 1. Verify that the organization exists.
        var organization = await _repository.GetByIdAsync(organizationId, cancellationToken);

        if (organization is null)
        {
            throw new KeyNotFoundException($"Organization '{organizationId}' was not found.");
        }

        // 2. Retrieve the tracked tenant database and organization.
        var tenantDatabase = await _tenantDatabaseRepository.GetByOrganizationIdAsync(
            organizationId,
            cancellationToken
        );

        if (tenantDatabase is null)
        {
            throw new InvalidOperationException(
                "This organization does not have a tenant database record."
            );
        }

        var trackedOrganization = tenantDatabase.Organization;

        // 3. Do not retry a suspended organization.
        if (trackedOrganization.Status == OrganizationStatus.Suspended)
        {
            throw new InvalidOperationException(
                "A suspended organization cannot be retried. Activate it through the appropriate administrative process first."
            );
        }

        // 4. Reset the failed tenant database.
        tenantDatabase.ResetForRetry();

        // 5. Reset organization status.
        trackedOrganization.UpdateStatus(OrganizationStatus.PendingProvisioning);

        // 6. Save both changes.
        await _tenantDatabaseRepository.SaveChangesAsync(cancellationToken);
    }
}
