
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportBook.Api.Data;
using SportBook.Api.DTOs.Bookings;
using SportBook.Api.Models;

namespace SportBook.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BookingsController : ControllerBase
{
    private readonly AppDbContext _context;

    public BookingsController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/bookings
    [HttpGet]
    public async Task<ActionResult<IEnumerable<BookingDto>>> GetBookings()
    {
        var bookings = await _context.Bookings
            .AsNoTracking()
            .Select(b => new BookingDto
            {
                Id = b.Id,
                CustomerId = b.CustomerId,
                CustomerName = b.Customer.FirstName + " " + b.Customer.LastName,
                FieldId = b.FieldId,
                FieldName = b.Field.Name,
                StartsAt = b.StartsAt,
                EndsAt = b.EndsAt,
                Status = b.Status,
                Notes = b.Notes
            })
            .ToListAsync();

        return Ok(bookings);
    }

    // GET: api/bookings/5
    [HttpGet("{id}")]
    public async Task<ActionResult<BookingDto>> GetBooking(int id)
    {
        var booking = await _context.Bookings
            .AsNoTracking()
            .Where(b => b.Id == id)
            .Select(b => new BookingDto
            {
                Id = b.Id,
                CustomerId = b.CustomerId,
                CustomerName = b.Customer.FirstName + " " + b.Customer.LastName,
                FieldId = b.FieldId,
                FieldName = b.Field.Name,
                StartsAt = b.StartsAt,
                EndsAt = b.EndsAt,
                Status = b.Status,
                Notes = b.Notes
            })
            .FirstOrDefaultAsync();

        if (booking == null)
            return NotFound(new { message = "Booking not found." });

        return Ok(booking);
    }

    // POST: api/bookings
    [HttpPost]
    public async Task<ActionResult<BookingDto>> CreateBooking(
        CreateBookingDto dto)
    {
        // Validate the time interval
        if (dto.StartsAt >= dto.EndsAt)
        {
            return BadRequest(new
            {
                message = "The end time must be after the start time."
            });
        }

        // Check if the customer exists
        var customerExists = await _context.Users
            .AnyAsync(u => u.Id == dto.CustomerId);

        if (!customerExists)
        {
            return BadRequest(new
            {
                message = "Customer does not exist."
            });
        }

        // Check if the field exists
        var fieldExists = await _context.Fields
            .AnyAsync(f => f.Id == dto.FieldId);

        if (!fieldExists)
        {
            return BadRequest(new
            {
                message = "Field does not exist."
            });
        }

        // Check for overlapping active bookings
        var hasConflict = await _context.Bookings
            .AnyAsync(b =>
                b.FieldId == dto.FieldId &&
                b.Status != BookingStatus.Cancelled &&
                b.StartsAt < dto.EndsAt &&
                b.EndsAt > dto.StartsAt);

        if (hasConflict)
        {
            return Conflict(new
            {
                message = "This field is already booked during the selected time."
            });
        }

        var booking = new Booking
        {
            CustomerId = dto.CustomerId,
            FieldId = dto.FieldId,
            StartsAt = dto.StartsAt,
            EndsAt = dto.EndsAt,
            Notes = dto.Notes,
            Status = BookingStatus.Pending
        };

        _context.Bookings.Add(booking);

        await _context.SaveChangesAsync();

        var createdBooking = await _context.Bookings
            .AsNoTracking()
            .Where(b => b.Id == booking.Id)
            .Select(b => new BookingDto
            {
                Id = b.Id,
                CustomerId = b.CustomerId,
                CustomerName = b.Customer.FirstName + " " + b.Customer.LastName,
                FieldId = b.FieldId,
                FieldName = b.Field.Name,
                StartsAt = b.StartsAt,
                EndsAt = b.EndsAt,
                Status = b.Status,
                Notes = b.Notes
            })
            .FirstAsync();

        return CreatedAtAction(
            nameof(GetBooking),
            new { id = booking.Id },
            createdBooking);
    }

    // PUT: api/bookings/5/cancel
    [HttpPut("{id}/cancel")]
    public async Task<IActionResult> CancelBooking(int id)
    {
        var booking = await _context.Bookings.FindAsync(id);

        if (booking == null)
            return NotFound(new { message = "Booking not found." });

        if (booking.Status == BookingStatus.Cancelled)
        {
            return BadRequest(new
            {
                message = "This booking is already cancelled."
            });
        }

        booking.Status = BookingStatus.Cancelled;

        await _context.SaveChangesAsync();

        return NoContent();
    }
}
