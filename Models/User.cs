
namespace SportBook.Api.Models;

public class User
{
    public int Id { get; set; }

    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    public ICollection<Field> OwnedFields { get; set; } = new List<Field>();

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
