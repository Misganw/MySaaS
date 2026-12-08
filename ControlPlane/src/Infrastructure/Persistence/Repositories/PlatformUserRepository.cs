using Application.Interfaces;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class PlatformUserRepository : IPlatformUserRepository
{
    private readonly AppDbContext _dbContext;

    public PlatformUserRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PlatformUser?> GetByEmailAsync(
        string email,
        CancellationToken cancellationToken = default
    )
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();

        return await _dbContext.PlatformUsers.FirstOrDefaultAsync(
            user => user.Email == normalizedEmail,
            cancellationToken
        );
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
