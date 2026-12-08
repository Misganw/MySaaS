using Application.Interfaces;

namespace Infrastructure.Tenancy;

public sealed class CurrentTenant : ICurrentTenant, ICurrentTenantSetter
{
    public Guid? OrganizationId { get; private set; }

    public string? DatabaseName { get; private set; }

    public string? ConnectionString { get; private set; }

    public bool IsResolved => OrganizationId.HasValue;

    public void SetTenant(Guid organizationId, string databaseName, string connectionString)
    {
        if (organizationId == Guid.Empty)
            throw new ArgumentException("Invalid organization ID.");

        if (string.IsNullOrWhiteSpace(databaseName))
            throw new ArgumentException("Database name is required.");

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Connection string is required.");

        if (IsResolved)
            throw new InvalidOperationException("Tenant has already been resolved.");

        OrganizationId = organizationId;
        DatabaseName = databaseName;
        ConnectionString = connectionString;
    }
}
