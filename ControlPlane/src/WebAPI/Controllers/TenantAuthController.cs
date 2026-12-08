using Application.DTOs.Auth;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebAPI.Controllers;

[ApiController]
[Route("api/tenant-auth")]
public class TenantAuthController : ControllerBase
{
    private readonly ITenantAuthenticationService _authenticationService;
    private readonly ITenantAuthenticationService _tenantAuthenticationService;

    public TenantAuthController(
        ITenantAuthenticationService authenticationService,
        ITenantAuthenticationService tenantAuthenticationService
    )
    {
        _authenticationService = authenticationService;
        _tenantAuthenticationService = tenantAuthenticationService;
    }

    // [AllowAnonymous]
    // [TenantDiscoveryRequired]
    // [HttpPost("login")]
    // public async Task<IActionResult> Login(
    //     [FromBody] TenantLoginRequest request,
    //     CancellationToken cancellationToken
    // )
    // {
    //     try
    //     {
    //         var result = await _authenticationService.LoginAsync(request, cancellationToken);

    //         return Ok(result);
    //     }
    //     catch (UnauthorizedAccessException ex)
    //     {
    //         return Unauthorized(new { message = ex.Message });
    //     }
    // }

    [HttpPost("login")]
    [AllowAnonymous]
    [TenantDiscoveryRequired]
    public async Task<IActionResult> Login(
        [FromHeader(Name = "X-Tenant-Code")] string tenantCode,
        [FromBody] TenantLoginRequest request,
        CancellationToken cancellationToken
    )
    {
        if (string.IsNullOrWhiteSpace(tenantCode))
        {
            return BadRequest(new { message = "X-Tenant-Code header is required." });
        }

        var result = await _tenantAuthenticationService.LoginAsync(request, cancellationToken);

        return Ok(result);
    }
}
