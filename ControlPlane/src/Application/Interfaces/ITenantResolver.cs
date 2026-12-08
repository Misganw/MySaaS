namespace Application.Interfaces;

public interface ITenantResolver
{
    Task ResolveAsync(Guid organizationId, CancellationToken cancellationToken = default);

    Task ResolveByCodeAsync(string organizationCode, CancellationToken cancellationToken = default);
}
