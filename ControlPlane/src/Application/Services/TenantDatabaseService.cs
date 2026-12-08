using Application.Interfaces;
using Domain.Entities;

namespace Application.Services;

public class TenantDatabaseService : ITenantDatabaseService
{
    private readonly ITenantDatabaseRepository _repository;

    public TenantDatabaseService(ITenantDatabaseRepository repository)
    {
        _repository = repository;
    }

    public async Task<TenantDatabase> CreatePendingAsync(
        Organization organization,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(organization);

        // An organization must have only one tenant database.
        var alreadyExists = await _repository.ExistsByOrganizationIdAsync(
            organization.Id,
            cancellationToken
        );

        if (alreadyExists)
        {
            throw new InvalidOperationException(
                $"A tenant database is already registered for organization '{organization.Code}'."
            );
        }

        // Generate a unique, PostgreSQL-compatible database name.
        var databaseName = GenerateDatabaseName(organization);

        var nameAlreadyExists = await _repository.ExistsByDatabaseNameAsync(
            databaseName,
            cancellationToken
        );

        if (nameAlreadyExists)
        {
            throw new InvalidOperationException(
                $"Tenant database name '{databaseName}' is already in use."
            );
        }

        // Create metadata only. Physical database creation comes later.
        var tenantDatabase = new TenantDatabase(organization.Id, databaseName);

        await _repository.AddAsync(tenantDatabase, cancellationToken);

        return tenantDatabase;
    }

    private static string GenerateDatabaseName(Organization organization)
    {
        var code = organization.Code.ToLowerInvariant();

        var slug = new string(
            code.Select(character =>
                    character is >= 'a' and <= 'z' or >= '0' and <= '9' ? character : '_'
                )
                .ToArray()
        );

        slug = slug.Trim('_');

        if (string.IsNullOrWhiteSpace(slug))
        {
            slug = "org";
        }

        // PostgreSQL identifiers have a maximum length of 63 bytes.
        // The GUID suffix helps ensure uniqueness.
        if (slug.Length > 47)
        {
            slug = slug[..47];
        }

        var uniqueSuffix = organization.Id.ToString("N")[..8];

        return $"tenant_{slug}_{uniqueSuffix}";
    }
}
