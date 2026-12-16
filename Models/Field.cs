namespace SportBook.Api.Models;

public class Field
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
    public SportType Sport { get; set; }

    public string Location { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public decimal PricePerHour { get; set; }

    public int OwnerId { get; set; }
    public User Owner { get; set; } = null!;

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}