using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Tenancy.Repositories;

public class TenantUserRepository : ITenantUserRepository
{
    private readonly TenantDbContext _context;

    public TenantUserRepository(TenantDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByEmailAsync(
        string email,
        CancellationToken cancellationToken = default
    )
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();

        return await _context
            .Users.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Email == normalizedEmail, cancellationToken);
    }
}
