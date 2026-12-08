using Application.DTOs.Auth;
using Application.Interfaces;
using Domain.Enums;

namespace Application.Services;

public class PlatformAuthenticationService : IPlatformAuthenticationService
{
    private readonly IPlatformUserRepository _platformUserRepository;
    private readonly IPasswordHashingService _passwordHashingService;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public PlatformAuthenticationService(
        IPlatformUserRepository platformUserRepository,
        IPasswordHashingService passwordHashingService,
        IJwtTokenGenerator jwtTokenGenerator
    )
    {
        _platformUserRepository = platformUserRepository;
        _passwordHashingService = passwordHashingService;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<PlatformLoginResponse?> LoginAsync(
        PlatformLoginRequest request,
        CancellationToken cancellationToken = default
    )
    {
        // 1. Find the platform administrator by email.
        var user = await _platformUserRepository.GetByEmailAsync(request.Email, cancellationToken);

        // 2. Reject unknown or inactive accounts.
        if (user is null || user.Status != PlatformUserStatus.Active || !user.IsEmailVerified)
        {
            return null;
        }

        // 3. Verify the submitted password against the BCrypt hash.
        var passwordIsValid = _passwordHashingService.VerifyPassword(
            request.Password,
            user.PasswordHash
        );

        if (!passwordIsValid)
        {
            return null;
        }

        // 4. Generate the JWT access token.
        var accessToken = _jwtTokenGenerator.GenerateToken(user, out var expiresAtUtc);

        // 5. Record the successful login.
        user.RecordSuccessfulLogin();

        await _platformUserRepository.SaveChangesAsync(cancellationToken);

        // 6. Return the authentication response.
        return new PlatformLoginResponse
        {
            AccessToken = accessToken,
            TokenType = "Bearer",
            ExpiresAtUtc = expiresAtUtc,
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role.ToString(),
        };
    }
}
