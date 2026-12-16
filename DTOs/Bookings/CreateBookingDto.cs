
using System.ComponentModel.DataAnnotations;

namespace SportBook.Api.DTOs.Bookings;

public class CreateBookingDto
{
    [Range(1, int.MaxValue)]
    public int CustomerId { get; set; }

    [Range(1, int.MaxValue)]
    public int FieldId { get; set; }

    public DateTime StartsAt { get; set; }

    public DateTime EndsAt { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}
