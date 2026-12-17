
namespace SportBook.Api.DTOs.Auth;

public class AuthResponseDto
{
    public string OwnerRequest { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;

    public int UserId { get; set; }

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }
}
