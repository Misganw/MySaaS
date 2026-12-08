using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Organization;

public class RegisterOrganizationRequest
{
    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(50, MinimumLength = 3)]
    [RegularExpression(
        @"^[A-Za-z0-9-]+$",
        ErrorMessage = "Organization code can contain only letters, numbers and hyphens."
    )]
    public string Code { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string ContactEmail { get; set; } = string.Empty;

    [StringLength(30)]
    public string? ContactPhone { get; set; }

    [Required]
    [RegularExpression(
        @"^[A-Za-z]{2}$",
        ErrorMessage = "Country code must contain exactly two letters."
    )]
    public string CountryCode { get; set; } = string.Empty;
}
