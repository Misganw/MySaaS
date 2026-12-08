using Application.DTOs.Organization;
using Domain.Entities;

namespace Application.Interfaces;

public interface IOrganizationService
{
    Task<OrganizationResponse> RegisterAsync(
        RegisterOrganizationRequest request,
        CancellationToken cancellationToken = default
    );

    Task<TenantDatabase> CreateTenantDatabaseMetadataAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default
    );
    Task<IReadOnlyList<OrganizationListItemResponse>> GetAllAsync(
        CancellationToken cancellationToken = default
    );

    Task<OrganizationDetailsResponse?> GetByIdAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default
    );

    Task UpdateStatusAsync(
        Guid organizationId,
        UpdateOrganizationStatusRequest request,
        CancellationToken cancellationToken = default
    );

    Task RetryProvisioningAsync(Guid organizationId, CancellationToken cancellationToken = default);
}
