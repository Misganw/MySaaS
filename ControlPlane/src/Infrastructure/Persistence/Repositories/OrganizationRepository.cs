using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class OrganizationRepository : IOrganizationRepository
{
    private readonly AppDbContext _context;

    public OrganizationRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> ExistsByCodeAsync(
        string code,
        CancellationToken cancellationToken = default
    )
    {
        return await _context.Organizations.AnyAsync(
            organization => organization.Code == code,
            cancellationToken
        );
    }

    public async Task AddAsync(
        Organization organization,
        CancellationToken cancellationToken = default
    )
    {
        await _context.Organizations.AddAsync(organization, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
    }

    // public async Task<Organization?> GetByIdAsync(
    //     Guid organizationId,
    //     CancellationToken cancellationToken = default
    // )
    // {
    //     return await _context
    //         .Organizations.AsNoTracking()
    //         .FirstOrDefaultAsync(
    //             organization => organization.Id == organizationId,
    //             cancellationToken
    //         );
    // }
    public async Task<Organization?> GetByIdAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default
    )
    {
        return await _context
            .Organizations.AsNoTracking()
            .Include(organization => organization.TenantDatabase)
            .FirstOrDefaultAsync(
                organization => organization.Id == organizationId,
                cancellationToken
            );
    }

    public async Task<IReadOnlyList<Organization>> GetAllAsync(
        CancellationToken cancellationToken = default
    )
    {
        return await _context
            .Organizations.AsNoTracking()
            .Include(organization => organization.TenantDatabase)
            .OrderByDescending(organization => organization.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        Organization organization,
        CancellationToken cancellationToken = default
    )
    {
        _context.Organizations.Attach(organization);

        _context.Entry(organization).Property(x => x.Status).IsModified = true;

        _context.Entry(organization).Property(x => x.UpdatedAtUtc).IsModified = true;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Organization?> GetByCodeAsync(
        string code,
        CancellationToken cancellationToken = default
    )
    {
        return await _context.Organizations.FirstOrDefaultAsync(
            x => x.Code == code,
            cancellationToken
        );
    }
}
