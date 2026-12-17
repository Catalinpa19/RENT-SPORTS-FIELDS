
using System.ComponentModel.DataAnnotations;

namespace SportBook.Api.DTOs.Auth;

public class RegisterDto
{
    public bool RequestOwner { get; set; }
    [Required]
    [StringLength(50, MinimumLength = 2)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(50, MinimumLength = 2)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string CaptchaToken { get; set; } = string.Empty;
}
