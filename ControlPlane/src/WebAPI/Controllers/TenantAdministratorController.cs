using Application.DTOs.Organization;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebAPI.Controllers;

[ApiController]
[Route("api/organizations/{organizationId:guid}/tenant-administrator")]
[Authorize(Policy = "OrganizationManagement")]
public sealed class TenantAdministratorController : ControllerBase
{
    private readonly ITenantAdministratorProvisioningService _provisioningService;

    public TenantAdministratorController(
        ITenantAdministratorProvisioningService provisioningService
    )
    {
        _provisioningService = provisioningService;
    }

    [HttpPost]
    public async Task<IActionResult> Provision(
        Guid organizationId,
        [FromBody] ProvisionTenantAdministratorRequest request,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await _provisioningService.ProvisionAsync(
                organizationId,
                request.Email,
                request.TemporaryPassword,
                cancellationToken
            );

            return Ok(new { message = "Tenant administrator provisioned successfully." });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
