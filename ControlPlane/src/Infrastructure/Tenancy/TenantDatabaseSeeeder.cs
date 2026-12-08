using Application.Interfaces;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Tenancy;

public sealed class TenantDatabaseSeeder : ITenantDatabaseSeeder
{
    private const string AdministratorRoleCode = "TENANT_ADMIN";

    private readonly ITenantDatabaseConnectionResolver _connectionResolver;

    public TenantDatabaseSeeder(ITenantDatabaseConnectionResolver connectionResolver)
    {
        _connectionResolver = connectionResolver;
    }

    public async Task SeedAsync(
        string databaseName,
        Guid organizationId,
        CancellationToken cancellationToken = default
    )
    {
        // 1. Resolve and verify tenant database ownership.
        var connectionString = await _connectionResolver.ResolveConnectionStringAsync(
            databaseName,
            organizationId,
            cancellationToken
        );

        // 2. Create a context for this tenant database.
        var options = new DbContextOptionsBuilder<TenantDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var db = new TenantDbContext(options);

        // 3. Start transaction.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // 4. Create default administrator role if missing.
        var administratorRole = await db.Roles.FirstOrDefaultAsync(
            x => x.Code == AdministratorRoleCode,
            cancellationToken
        );

        if (administratorRole is null)
        {
            administratorRole = new Role(
                name: "Administrator",
                code: AdministratorRoleCode,
                description: "Initial administrator of the organization.",
                isSystemRole: true
            );

            db.Roles.Add(administratorRole);
        }

        // 5. Define default system permissions.
        var defaultPermissions = new[]
        {
            ("View Users", "USERS_VIEW", "Users"),
            ("Create Users", "USERS_CREATE", "Users"),
            ("Update Users", "USERS_UPDATE", "Users"),
            ("Delete Users", "USERS_DELETE", "Users"),
            ("View Employees", "EMPLOYEES_VIEW", "Employees"),
            ("Create Employees", "EMPLOYEES_CREATE", "Employees"),
            ("Update Employees", "EMPLOYEES_UPDATE", "Employees"),
            ("Delete Employees", "EMPLOYEES_DELETE", "Employees"),
            ("View Departments", "DEPARTMENTS_VIEW", "Departments"),
            ("Create Departments", "DEPARTMENTS_CREATE", "Departments"),
            ("Update Departments", "DEPARTMENTS_UPDATE", "Departments"),
            ("Delete Departments", "DEPARTMENTS_DELETE", "Departments"),
            ("View Positions", "POSITIONS_VIEW", "Positions"),
            ("Create Positions", "POSITIONS_CREATE", "Positions"),
            ("Update Positions", "POSITIONS_UPDATE", "Positions"),
            ("Delete Positions", "POSITIONS_DELETE", "Positions"),
            ("View Roles", "ROLES_VIEW", "Roles"),
            ("Manage Roles", "ROLES_MANAGE", "Roles"),
            ("View Permissions", "PERMISSIONS_VIEW", "Permissions"),
        };

        // 6. Load existing permissions.
        var permissions = await db.Permissions.ToDictionaryAsync(x => x.Code, cancellationToken);

        // 7. Insert missing permissions.
        foreach (var item in defaultPermissions)
        {
            var (name, code, module) = item;

            if (permissions.ContainsKey(code))
                continue;

            var permission = new Permission(
                name: name,
                code: code,
                module: module,
                description: $"{name} permission."
            );

            db.Permissions.Add(permission);

            permissions.Add(code, permission);
        }

        // 8. Assign all default permissions to TENANT_ADMIN.
        var existingPermissionIds = await db
            .RolePermissions.Where(x => x.RoleId == administratorRole.Id)
            .Select(x => x.PermissionId)
            .ToHashSetAsync(cancellationToken);

        foreach (var permission in permissions.Values)
        {
            if (existingPermissionIds.Contains(permission.Id))
                continue;

            db.RolePermissions.Add(new RolePermission(administratorRole.Id, permission.Id));
        }

        // 9. Save everything.
        await db.SaveChangesAsync(cancellationToken);

        // 10. Commit transaction.
        await transaction.CommitAsync(cancellationToken);
    }
}
