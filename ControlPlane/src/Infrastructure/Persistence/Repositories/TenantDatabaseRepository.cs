using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class TenantDatabaseRepository : ITenantDatabaseRepository
{
    private readonly AppDbContext _context;

    public TenantDatabaseRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> ExistsByOrganizationIdAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default
    )
    {
        return await _context.TenantDatabases.AnyAsync(
            td => td.OrganizationId == organizationId,
            cancellationToken
        );
    }

    public async Task<bool> ExistsByDatabaseNameAsync(
        string databaseName,
        CancellationToken cancellationToken = default
    )
    {
        return await _context.TenantDatabases.AnyAsync(
            td => td.DatabaseName == databaseName,
            cancellationToken
        );
    }

    public async Task AddAsync(
        TenantDatabase tenantDatabase,
        CancellationToken cancellationToken = default
    )
    {
        await _context.TenantDatabases.AddAsync(tenantDatabase, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<TenantDatabase?> GetByOrganizationIdAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default
    )
    {
        return await _context
            .TenantDatabases.Include(td => td.Organization)
            .FirstOrDefaultAsync(td => td.OrganizationId == organizationId, cancellationToken);
    }

    public async Task<List<TenantDatabase>> GetPendingAsync(
        int batchSize,
        CancellationToken cancellationToken = default
    )
    {
        if (batchSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(batchSize));

        return await _context
            .TenantDatabases.Include(td => td.Organization)
            .Where(td => td.Status == TenantDatabaseStatus.PendingProvisioning)
            .OrderBy(td => td.CreatedAtUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}
