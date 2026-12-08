using Domain.Entities;

namespace Application.Interfaces;

public interface ITenantDatabaseService
{
    Task<TenantDatabase> CreatePendingAsync(
        Organization organization,
        CancellationToken cancellationToken = default
    );
}
