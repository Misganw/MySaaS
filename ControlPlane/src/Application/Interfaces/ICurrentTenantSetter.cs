namespace Infrastructure.Tenancy;

public interface ICurrentTenantSetter
{
    void SetTenant(Guid organizationId, string databaseName, string connectionString);
}
