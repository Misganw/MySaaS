using Application.DTOs.Auth;
using Application.Interfaces;

namespace Application.Services;

public class TenantAuthenticationService : ITenantAuthenticationService
{
    private readonly ITenantUserRepository _userRepository;
    private readonly ITenantPasswordVerifier _passwordVerifier;
    private readonly ITenantTokenGenerator _tokenGenerator;
    private readonly ICurrentTenant _currentTenant;

    public TenantAuthenticationService(
        ITenantUserRepository userRepository,
        ITenantPasswordVerifier passwordVerifier,
        ITenantTokenGenerator tokenGenerator,
        ICurrentTenant currentTenant
    )
    {
        _userRepository = userRepository;
        _passwordVerifier = passwordVerifier;
        _tokenGenerator = tokenGenerator;
        _currentTenant = currentTenant;
    }

    public async Task<TenantLoginResponse> LoginAsync(
        TenantLoginRequest request,
        CancellationToken cancellationToken = default
    )
    {
        if (!_currentTenant.IsResolved || !_currentTenant.OrganizationId.HasValue)
        {
            throw new InvalidOperationException("Tenant context has not been resolved.");
        }

        var organizationId = _currentTenant.OrganizationId.Value;

        var user = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);

        // Use the same generic error for unknown email and wrong password.
        if (user is null || !_passwordVerifier.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        if (!user.IsEmailVerified)
        {
            throw new UnauthorizedAccessException("Please verify your email before signing in.");
        }

        // Do not allow locked, disabled, or otherwise inactive accounts.
        if (!string.Equals(user.Status.ToString(), "Active", StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("This account is not active.");
        }

        var generatedToken = _tokenGenerator.Generate(user.Id, user.Email, organizationId);

        return new TenantLoginResponse
        {
            AccessToken = generatedToken.AccessToken,
            ExpiresAtUtc = generatedToken.ExpiresAtUtc,
            UserId = user.Id,
            OrganizationId = organizationId,
            Email = user.Email,
        };
    }
}
