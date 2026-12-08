using Application.DTOs.Auth;

namespace Application.Interfaces;

public interface ITenantAuthenticationService
{
    Task<TenantLoginResponse> LoginAsync(
        TenantLoginRequest request,
        CancellationToken cancellationToken = default
    );
}
