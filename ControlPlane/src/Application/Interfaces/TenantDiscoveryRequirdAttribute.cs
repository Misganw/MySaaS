namespace Application.Interfaces;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class TenantDiscoveryRequiredAttribute : Attribute { }
