using Domain.Enums;

namespace Domain.Entities;

public class TenantDatabase
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid OrganizationId { get; private set; }

    public string DatabaseName { get; private set; } = string.Empty;

    public TenantDatabaseStatus Status { get; private set; } =
        TenantDatabaseStatus.PendingProvisioning;

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; private set; }

    public DateTime? ProvisionedAtUtc { get; private set; }

    public string? FailureReason { get; private set; }

    // Navigation property
    public Organization Organization { get; private set; } = null!;

    private TenantDatabase() { }

    public TenantDatabase(Guid organizationId, string databaseName)
    {
        if (organizationId == Guid.Empty)
        {
            throw new ArgumentException("Organization ID cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new ArgumentException("Database name is required.");
        }

        var normalizedName = databaseName.Trim().ToLowerInvariant();

        if (
            normalizedName.Length > 63
            || normalizedName.Any(c =>
                !((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_')
            )
        )
        {
            throw new ArgumentException(
                "Database name must contain only lowercase letters, numbers, and underscores, with a maximum of 63 characters."
            );
        }

        OrganizationId = organizationId;
        DatabaseName = normalizedName;

        Status = TenantDatabaseStatus.PendingProvisioning;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public void StartProvisioning()
    {
        if (Status == TenantDatabaseStatus.Active || Status == TenantDatabaseStatus.Suspended)
        {
            throw new InvalidOperationException(
                "This tenant database cannot enter provisioning from its current status."
            );
        }

        Status = TenantDatabaseStatus.Provisioning;
        FailureReason = null;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void MarkProvisioned()
    {
        Status = TenantDatabaseStatus.Active;
        ProvisionedAtUtc = DateTime.UtcNow;
        FailureReason = null;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void MarkProvisioningFailed(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Failure reason is required.");
        }

        Status = TenantDatabaseStatus.ProvisioningFailed;
        FailureReason = reason.Length > 1000 ? reason[..1000] : reason;

        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Suspend()
    {
        if (Status != TenantDatabaseStatus.Active)
        {
            throw new InvalidOperationException("Only an active tenant database can be suspended.");
        }

        Status = TenantDatabaseStatus.Suspended;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void ResetForRetry()
    {
        if (Status != TenantDatabaseStatus.ProvisioningFailed)
        {
            throw new InvalidOperationException(
                "Only failed tenant database provisioning can be retried."
            );
        }

        Status = TenantDatabaseStatus.PendingProvisioning;
        FailureReason = null;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
