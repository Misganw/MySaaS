using Domain.Entities;

namespace Application.Interfaces;

public interface IOrganizationRepository
{
    Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task AddAsync(Organization organization, CancellationToken cancellationToken = default);
    Task<Organization?> GetByIdAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default
    );
    Task<IReadOnlyList<Organization>> GetAllAsync(CancellationToken cancellationToken = default);

    Task UpdateAsync(Organization organization, CancellationToken cancellationToken = default);
    Task<Organization?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
}
