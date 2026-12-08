namespace Domain.Enums;

public enum TenantDatabaseStatus
{
    PendingProvisioning = 1,
    Provisioning = 2,
    Active = 3,
    ProvisioningFailed = 4,
    Suspended = 5,
}
