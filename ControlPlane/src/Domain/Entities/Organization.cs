using Domain.Enums;

namespace Domain.Entities;

public class Organization
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    public string ContactEmail { get; private set; } = string.Empty;
    public string? ContactPhone { get; private set; }
    public string CountryCode { get; private set; } = string.Empty;
    public OrganizationStatus Status { get; private set; } = OrganizationStatus.PendingProvisioning;
    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; private set; }
    public TenantDatabase? TenantDatabase { get; private set; }

    private Organization()
    {
        // Required by Entity Framework Core
    }

    public Organization(
        string name,
        string code,
        string contactEmail,
        string countryCode,
        string? contactPhone = null
    )
    {
        Name = name.Trim();
        Code = code.Trim().ToUpperInvariant();
        ContactEmail = contactEmail.Trim().ToLowerInvariant();
        CountryCode = countryCode.Trim().ToUpperInvariant();
        ContactPhone = contactPhone?.Trim();

        Status = OrganizationStatus.PendingProvisioning;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public void UpdateStatus(OrganizationStatus status)
    {
        Status = status;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
