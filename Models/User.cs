
namespace SportBook.Api.Models;

public class User : Person
{
    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; }
    public OwnerRequestState OwnerRequest { get; set; }

    public ICollection<Field> OwnedFields { get; set; } = new List<Field>();

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
