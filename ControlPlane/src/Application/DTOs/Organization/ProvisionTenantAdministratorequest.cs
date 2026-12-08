using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Organization;

public class ProvisionTenantAdministratorRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(12)]
    public string TemporaryPassword { get; set; } = string.Empty;
}
