using Domain.Enums;

namespace Application.DTOs.Organization;

public class OrganizationDetailsResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public string ContactEmail { get; set; } = string.Empty;

    public string? ContactPhone { get; set; }

    public string CountryCode { get; set; } = string.Empty;

    public OrganizationStatus Status { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    // Tenant database information
    public Guid? TenantDatabaseId { get; set; }

    public string? TenantDatabaseName { get; set; }

    public TenantDatabaseStatus? TenantDatabaseStatus { get; set; }

    public string? TenantDatabaseFailureReason { get; set; }

    public DateTime? TenantDatabaseCreatedAtUtc { get; set; }

    public DateTime? TenantDatabaseUpdatedAtUtc { get; set; }

    public DateTime? TenantDatabaseProvisionedAtUtc { get; set; }
}
