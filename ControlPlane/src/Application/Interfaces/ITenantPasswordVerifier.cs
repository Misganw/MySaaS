namespace Application.Interfaces;

public interface ITenantPasswordVerifier
{
    bool Verify(string password, string passwordHash);
}
