using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace Infrastructure.Tenancy;

public sealed class TenantAdministratorProvisioner : ITenantAdministratorProvisioner
{
    private const string AdministratorRoleCode = "TENANT_ADMIN";

    private readonly ITenantDatabaseConnectionResolver _connectionResolver;
    private readonly IPasswordHashingService _passwordHashingService;

    public TenantAdministratorProvisioner(
        ITenantDatabaseConnectionResolver connectionResolver,
        IPasswordHashingService passwordHashingService
    )
    {
        _connectionResolver = connectionResolver;
        _passwordHashingService = passwordHashingService;
    }

    public async Task ProvisionAsync(
        string databaseName,
        Guid organizationId,
        string email,
        string temporaryPassword,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Administrator email is required.");

        if (string.IsNullOrWhiteSpace(temporaryPassword))
            throw new ArgumentException("Temporary password is required.");

        email = email.Trim().ToLowerInvariant();

        // Resolve and verify that this database belongs to the organization.
        var connectionString = await _connectionResolver.ResolveConnectionStringAsync(
            databaseName,
            organizationId,
            cancellationToken
        );

        // Build a dedicated context for the selected tenant database.
        var options = new DbContextOptionsBuilder<TenantDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var db = new TenantDbContext(options);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var existingUser = await db
            .Users.Include(x => x.UserRoles)
                .ThenInclude(x => x.Role)
            .FirstOrDefaultAsync(x => x.Email == email, cancellationToken);

        if (existingUser is not null)
        {
            var alreadyAdministrator = existingUser.UserRoles.Any(x =>
                x.Role.Code == AdministratorRoleCode
            );

            if (alreadyAdministrator)
            {
                // Safe retry: do not create another account or change its password.
                return;
            }

            throw new InvalidOperationException(
                "This email already belongs to a tenant user who is not the initial administrator."
            );
        }

        var administratorRole = await db.Roles.FirstOrDefaultAsync(
            x => x.Code == AdministratorRoleCode,
            cancellationToken
        );

        if (administratorRole is null)
        {
            administratorRole = new Role(
                name: "Administrator",
                code: AdministratorRoleCode,
                description: "Initial administrator of this organization.",
                isSystemRole: true
            );

            db.Roles.Add(administratorRole);
        }
        else if (!administratorRole.IsActive)
        {
            administratorRole.Activate();
        }

        var passwordHash = _passwordHashingService.HashPassword(temporaryPassword);

        var administrator = new User(email, passwordHash);

        // This initial account is created by an authenticated platform administrator.
        administrator.VerifyEmail();
        administrator.ChangeStatus(UserStatus.Active);

        db.Users.Add(administrator);

        db.UserRoles.Add(new UserRole(administrator.Id, administratorRole.Id));

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
