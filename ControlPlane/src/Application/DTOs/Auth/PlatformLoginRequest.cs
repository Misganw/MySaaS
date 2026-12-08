using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Auth;

public class PlatformLoginRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}
