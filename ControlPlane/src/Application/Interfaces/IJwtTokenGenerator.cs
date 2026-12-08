using Domain.Entities;

namespace Application.Interfaces;

public interface IJwtTokenGenerator
{
    string GenerateToken(PlatformUser user, out DateTime expiresAtUtc);
}
