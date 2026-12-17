
using SportBook.Api.Models;

namespace SportBook.Api.DTOs.Bookings;

public class BookingDto
{
    public int Id { get; set; }

    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;

    public int FieldId { get; set; }
    public string FieldName { get; set; } = string.Empty;

    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }

    public BookingStatus Status { get; set; }

    public string? Notes { get; set; }
    public bool Paid { get; set; }
    public bool CheckoutPending { get; set; }
    public long? AmountBani { get; set; }
}
