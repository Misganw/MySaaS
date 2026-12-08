using Domain.Entities;

namespace Application.Interfaces;

public interface ITenantUserRepository
{
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
}
