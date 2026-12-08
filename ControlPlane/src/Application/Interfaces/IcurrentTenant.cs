namespace Application.Interfaces;

public interface ICurrentTenant
{
    Guid? OrganizationId { get; }

    string? DatabaseName { get; }
    string? ConnectionString { get; }
    bool IsResolved { get; }
}
