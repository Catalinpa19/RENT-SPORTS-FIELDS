
using System.ComponentModel.DataAnnotations;

namespace SportBook.Api.DTOs.Auth;

public class LoginDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string CaptchaToken { get; set; } = string.Empty;
}
