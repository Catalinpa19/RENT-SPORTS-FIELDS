
using SportBook.Api.Models;

namespace SportBook.Api.DTOs.Admin;

public class UserAdminDto
{
    public string OwnerRequest { get; set; } = string.Empty;
    public int UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
}
