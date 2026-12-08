using Application.DTOs.Auth;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebAPI.Controllers;

[ApiController]
[Route("api/platform-auth")]
public class PlatformAuthController : ControllerBase
{
    private readonly IPlatformAuthenticationService _authenticationService;

    public PlatformAuthController(IPlatformAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] PlatformLoginRequest request,
        CancellationToken cancellationToken
    )
    {
        var result = await _authenticationService.LoginAsync(request, cancellationToken);

        if (result is null)
        {
            return Unauthorized(
                new { message = "Invalid email or password, or account is inactive." }
            );
        }

        return Ok(result);
    }
}
