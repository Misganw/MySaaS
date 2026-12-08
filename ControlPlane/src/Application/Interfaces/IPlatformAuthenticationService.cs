using Application.DTOs.Auth;

namespace Application.Interfaces;

public interface IPlatformAuthenticationService
{
    Task<PlatformLoginResponse?> LoginAsync(
        PlatformLoginRequest request,
        CancellationToken cancellationToken = default);
}