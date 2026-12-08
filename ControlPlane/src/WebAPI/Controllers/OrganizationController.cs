using Application.DTOs.Organization;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebAPI.Controllers;

[ApiController]
[Route("api/organizations")]
// [Authorize(Roles = "SuperAdmin,OperationsAdmin")]
[Authorize(Policy = "OrganizationManagement")]
public class OrganizationsController : ControllerBase
{
    private readonly IOrganizationService _organizationService;

    public OrganizationsController(IOrganizationService organizationService)
    {
        _organizationService = organizationService;
    }

    [HttpPost]
    [Authorize(Policy = "OrganizationManagement")]
    public async Task<IActionResult> Register(
        [FromBody] RegisterOrganizationRequest request,
        CancellationToken cancellationToken
    )
    {
        try
        {
            var result = await _organizationService.RegisterAsync(request, cancellationToken);

            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("{organizationId:guid}/tenant-database")]
    [Authorize(Policy = "OrganizationManagement")]
    public async Task<IActionResult> CreateTenantDatabaseMetadata(
        Guid organizationId,
        CancellationToken cancellationToken
    )
    {
        try
        {
            var result = await _organizationService.CreateTenantDatabaseMetadataAsync(
                organizationId,
                cancellationToken
            );

            return Ok(
                new
                {
                    result.Id,
                    result.OrganizationId,
                    result.DatabaseName,
                    result.Status,
                    result.CreatedAtUtc,
                }
            );
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpGet]
    [Authorize(Policy = "PlatformReadAccess")]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var organizations = await _organizationService.GetAllAsync(cancellationToken);

        return Ok(organizations);
    }

    [HttpGet("{organizationId:guid}")]
    [Authorize(Policy = "PlatformReadAccess")]
    public async Task<IActionResult> GetById(
        Guid organizationId,
        CancellationToken cancellationToken
    )
    {
        var organization = await _organizationService.GetByIdAsync(
            organizationId,
            cancellationToken
        );

        if (organization is null)
        {
            return NotFound(new { message = $"Organization '{organizationId}' was not found." });
        }

        return Ok(organization);
    }

    [HttpPut("{organizationId:guid}/status")]
    [Authorize(Policy = "OrganizationManagement")]
    public async Task<IActionResult> UpdateStatus(
        Guid organizationId,
        [FromBody] UpdateOrganizationStatusRequest request,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await _organizationService.UpdateStatusAsync(
                organizationId,
                request,
                cancellationToken
            );

            return Ok(
                new
                {
                    message = "Organization status updated successfully.",
                    organizationId,
                    status = request.Status,
                }
            );
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("{organizationId:guid}/retry-provisioning")]
    [Authorize(Policy = "OrganizationManagement")]
    public async Task<IActionResult> RetryProvisioning(
        Guid organizationId,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await _organizationService.RetryProvisioningAsync(organizationId, cancellationToken);

            return Accepted(
                new
                {
                    message = "Tenant database provisioning retry has been queued.",
                    organizationId,
                    organizationStatus = "PendingProvisioning",
                    tenantDatabaseStatus = "PendingProvisioning",
                }
            );
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("{organizationId:guid}/tenant-database/adopt")]
    [Authorize(Policy = "OrganizationManagement")]
    public async Task<IActionResult> AdoptTenantDatabase(
        Guid organizationId,
        [FromServices] ITenantProvisioningService provisioningService,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await provisioningService.AdoptExistingDatabaseAsync(organizationId, cancellationToken);

            return Ok(
                new
                {
                    message = "Tenant database identity verified or initialized successfully.",
                    organizationId,
                }
            );
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("{organizationId:guid}/tenant-database/upgrade")]
    [Authorize(Policy = "OrganizationManagement")]
    public async Task<IActionResult> UpgradeTenantDatabase(
        Guid organizationId,
        [FromServices] ITenantProvisioningService provisioningService,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await provisioningService.UpgradeExistingDatabaseAsync(
                organizationId,
                cancellationToken
            );

            return Ok(
                new
                {
                    message = "Tenant database ownership verified and migrations applied successfully.",
                    organizationId,
                }
            );
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}
