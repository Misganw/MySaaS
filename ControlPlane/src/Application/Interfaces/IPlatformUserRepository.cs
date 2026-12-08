using Domain.Entities;

namespace Application.Interfaces;

public interface IPlatformUserRepository
{
    Task<PlatformUser?> GetByEmailAsync(
        string email,
        CancellationToken cancellationToken = default
    );

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
