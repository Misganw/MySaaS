namespace Application.Interfaces;

public record GeneratedTenantToken(string AccessToken, DateTime ExpiresAtUtc);

public interface ITenantTokenGenerator
{
    GeneratedTenantToken Generate(Guid userId, string email, Guid organizationId);
}
