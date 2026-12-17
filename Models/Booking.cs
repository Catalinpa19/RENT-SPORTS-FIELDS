namespace SportBook.Api.Models;

public class Booking
{
    public int Id { get; set; }

    public int CustomerId { get; set; }
    public User Customer { get; set; } = null!;

    public int FieldId { get; set; }
    public Field Field { get; set; } = null!;

    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }

    public BookingStatus Status { get; set; }

    public string? Notes { get; set; }
    public string? CheckoutId { get; set; }
    public long? AmountBani { get; set; }
    public DateTime? PaidAt { get; set; }
}
