using Application.Interfaces;
using Domain.Enums;

namespace Application.Services;

public class TenantProvisioningService : ITenantProvisioningService
{
    private readonly ITenantDatabaseRepository _repository;
    private readonly ITenantDatabaseProvisioner _provisioner;
    private readonly ITenantDatabaseMigrator _migrator;
    private readonly ITenantDatabaseSeeder _seeder;

    public TenantProvisioningService(
        ITenantDatabaseRepository repository,
        ITenantDatabaseProvisioner provisioner,
        ITenantDatabaseMigrator migrator,
        ITenantDatabaseSeeder seeder
    )
    {
        _repository = repository;
        _provisioner = provisioner;
        _migrator = migrator;
        _seeder = seeder;
    }

    public async Task ProcessPendingAsync(CancellationToken cancellationToken = default)
    {
        var pendingDatabases = await _repository.GetPendingAsync(batchSize: 10, cancellationToken);

        foreach (var tenantDatabase in pendingDatabases)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var organization = tenantDatabase.Organization;

            try
            {
                // STEP 1: Mark tenant database as provisioning.
                tenantDatabase.StartProvisioning();

                if (organization.Status != OrganizationStatus.Suspended)
                {
                    organization.UpdateStatus(OrganizationStatus.Provisioning);
                }

                await _repository.SaveChangesAsync(cancellationToken);

                // STEP 2: Create the physical PostgreSQL database.
                // Also initializes tenant_info or verifies existing ownership.
                await _provisioner.CreateDatabaseAsync(
                    tenantDatabase.DatabaseName,
                    tenantDatabase.OrganizationId,
                    cancellationToken
                );

                // STEP 3: Apply tenant database migrations.
                await _migrator.MigrateAsync(
                    tenantDatabase.DatabaseName,
                    tenantDatabase.OrganizationId,
                    cancellationToken
                );
                // STEP 4: Seed default tenant records.
                await _seeder.SeedAsync(
                    tenantDatabase.DatabaseName,
                    tenantDatabase.OrganizationId,
                    cancellationToken
                );
                // STEP 4: Mark tenant database as active.
                tenantDatabase.MarkProvisioned();

                // STEP 5: Activate organization.
                if (organization.Status != OrganizationStatus.Suspended)
                {
                    organization.UpdateStatus(OrganizationStatus.Active);
                }

                await _repository.SaveChangesAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                // Any failure prevents tenant activation.
                tenantDatabase.MarkProvisioningFailed(ex.Message);

                if (organization.Status != OrganizationStatus.Suspended)
                {
                    organization.UpdateStatus(OrganizationStatus.ProvisioningFailed);
                }

                await _repository.SaveChangesAsync(cancellationToken);
            }
        }
    }

    public async Task AdoptExistingDatabaseAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default
    )
    {
        if (organizationId == Guid.Empty)
        {
            throw new ArgumentException("Organization ID cannot be empty.", nameof(organizationId));
        }

        var tenantDatabase = await _repository.GetByOrganizationIdAsync(
            organizationId,
            cancellationToken
        );

        if (tenantDatabase is null)
        {
            throw new KeyNotFoundException(
                "No tenant database record exists for this organization."
            );
        }

        // Verify or initialize ownership of the existing database.
        await _provisioner.AdoptExistingDatabaseAsync(
            tenantDatabase.DatabaseName,
            tenantDatabase.OrganizationId,
            cancellationToken
        );
    }

    public async Task UpgradeExistingDatabaseAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default
    )
    {
        if (organizationId == Guid.Empty)
        {
            throw new ArgumentException("Organization ID cannot be empty.", nameof(organizationId));
        }

        // STEP 1: Retrieve the registered tenant database.
        var tenantDatabase = await _repository.GetByOrganizationIdAsync(
            organizationId,
            cancellationToken
        );

        if (tenantDatabase is null)
        {
            throw new KeyNotFoundException(
                "No tenant database is registered for this organization."
            );
        }

        // STEP 2: Verify or initialize tenant ownership.
        // This does not create a missing physical database.
        await _provisioner.AdoptExistingDatabaseAsync(
            tenantDatabase.DatabaseName,
            tenantDatabase.OrganizationId,
            cancellationToken
        );

        // STEP 3: Apply all pending tenant migrations.
        await _migrator.MigrateAsync(
            tenantDatabase.DatabaseName,
            tenantDatabase.OrganizationId,
            cancellationToken
        );
        // STEP 4: Ensure all default tenant records exist.
        await _seeder.SeedAsync(
            tenantDatabase.DatabaseName,
            tenantDatabase.OrganizationId,
            cancellationToken
        );
        // STEP 4: Record successful provisioning.
        tenantDatabase.MarkProvisioned();

        if (tenantDatabase.Organization.Status != OrganizationStatus.Suspended)
        {
            tenantDatabase.Organization.UpdateStatus(OrganizationStatus.Active);
        }

        await _repository.SaveChangesAsync(cancellationToken);
    }
}
