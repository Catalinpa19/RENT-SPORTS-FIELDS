
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportBook.Api.Data;
using SportBook.Api.DTOs.Bookings;
using SportBook.Api.Models;
using SportBook.Api.Services;

namespace SportBook.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BookingsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public BookingsController(
        AppDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    private int CurrentUserId => _currentUser.UserId;

    private IQueryable<Booking> AccessibleBookings()
    {
        if (_currentUser.IsInRole("Admin"))
            return _context.Bookings;

        if (_currentUser.IsInRole("Owner"))
            return _context.Bookings.Where(
                b => b.Field.OwnerId == CurrentUserId);

        return _context.Bookings.Where(
            b => b.CustomerId == CurrentUserId);
    }

    private static IQueryable<BookingDto> ProjectBookings(
        IQueryable<Booking> bookings)
    {
        return bookings.Select(b => new BookingDto
        {
            Id = b.Id,
            CustomerId = b.CustomerId,
            CustomerName = b.Customer.FirstName + " " + b.Customer.LastName,
            FieldId = b.FieldId,
            FieldName = b.Field.Name,
            StartsAt = b.StartsAt,
            EndsAt = b.EndsAt,
            Status = b.Status,
            Paid = b.PaidAt != null,
            CheckoutPending = b.CheckoutId != null && b.PaidAt == null,
            AmountBani = b.AmountBani,
            Notes = b.Notes
        });
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<BookingDto>>> GetBookings()
    {
        var bookings = await ProjectBookings(
            AccessibleBookings().AsNoTracking())
            .ToListAsync();

        return Ok(bookings);
    }

    [AllowAnonymous]
    [HttpGet("availability")]
    public async Task<IActionResult> Availability(int fieldId, DateTime from, DateTime to, CancellationToken ct)
    {
        if (fieldId <= 0 || !BookingRules.UsesUtc(from, to) || to <= from || to - from > TimeSpan.FromHours(26))
            return BadRequest(new { message = "Interval invalid." });
        var busy = await _context.Bookings.AsNoTracking()
            .Where(b => b.FieldId == fieldId && b.Status != BookingStatus.Cancelled &&
                b.StartsAt < to && b.EndsAt > from)
            .OrderBy(b => b.StartsAt)
            .Select(b => new { b.StartsAt, b.EndsAt }).ToListAsync(ct);
        return Ok(busy);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<BookingDto>> GetBooking(int id)
    {
        var booking = await ProjectBookings(
            AccessibleBookings()
                .AsNoTracking()
                .Where(b => b.Id == id))
            .FirstOrDefaultAsync();

        if (booking == null)
            return NotFound(new { message = "Booking not found." });

        return Ok(booking);
    }

    [HttpPost]
    [Authorize(Roles = "Customer")]
    public async Task<ActionResult<BookingDto>> CreateBooking(
        CreateBookingDto dto)
    {
        if (!BookingRules.HasValidInterval(dto.StartsAt, dto.EndsAt))
        {
            return BadRequest(new
            {
                message = "The end time must be after the start time."
            });
        }

        if (!BookingRules.UsesUtc(dto.StartsAt, dto.EndsAt))
        {
            return BadRequest(new
            {
                message = "Booking dates must be provided in UTC."
            });
        }

        if (!BookingRules.StartsInFuture(dto.StartsAt, DateTime.UtcNow))
        {
            return BadRequest(new
            {
                message = "Bookings must start in the future."
            });
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        await _context.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock({dto.FieldId})");

        var fieldExists = await _context.Fields
            .AnyAsync(f => f.Id == dto.FieldId);

        if (!fieldExists)
        {
            return BadRequest(new
            {
                message = "Field does not exist."
            });
        }

        var hasConflict = await _context.Bookings.AnyAsync(b =>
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
            CustomerId = CurrentUserId,
            FieldId = dto.FieldId,
            StartsAt = dto.StartsAt,
            EndsAt = dto.EndsAt,
            Notes = dto.Notes?.Trim(),
            Status = BookingStatus.Pending
        };

        _context.Bookings.Add(booking);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        var result = await ProjectBookings(
            _context.Bookings
                .AsNoTracking()
                .Where(b => b.Id == booking.Id))
            .FirstAsync();

        return CreatedAtAction(
            nameof(GetBooking),
            new { id = booking.Id },
            result);
    }

    [HttpPut("{id}/confirm")]
    [Authorize(Roles = "Owner,Admin")]
    public async Task<IActionResult> ConfirmBooking(int id)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var booking = await _context.Bookings
            .Include(b => b.Field)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (booking == null)
        {
            return NotFound(new
            {
                message = "Booking not found."
            });
        }

        await _context.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock({booking.FieldId})");

        await _context.Entry(booking).ReloadAsync();
        await _context.Entry(booking).Reference(b => b.Field).LoadAsync();

        if (_currentUser.IsInRole("Owner") &&
            booking.Field.OwnerId != CurrentUserId)
        {
            return Forbid();
        }

        if (booking.Status != BookingStatus.Pending)
        {
            return BadRequest(new
            {
                message = "Only pending bookings can be confirmed."
            });
        }

        var conflict = await _context.Bookings.AnyAsync(b =>
            b.Id != booking.Id &&
            b.FieldId == booking.FieldId &&
            b.Status == BookingStatus.Confirmed &&
            b.StartsAt < booking.EndsAt &&
            b.EndsAt > booking.StartsAt);

        if (conflict)
        {
            return Conflict(new
            {
                message = "Another confirmed booking overlaps this time."
            });
        }

        booking.Status = BookingStatus.Confirmed;
        booking.AmountBani = PaymentRules.Price(booking);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return NoContent();
    }

    [HttpPut("{id}/reject")]
    [Authorize(Roles = "Owner,Admin")]
    public async Task<IActionResult> RejectBooking(int id)
    {
        var booking = await _context.Bookings
            .Include(b => b.Field)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (booking == null)
        {
            return NotFound(new
            {
                message = "Booking not found."
            });
        }

        if (_currentUser.IsInRole("Owner") &&
            booking.Field.OwnerId != CurrentUserId)
        {
            return Forbid();
        }

        if (booking.Status != BookingStatus.Pending)
        {
            return BadRequest(new
            {
                message = "Only pending bookings can be rejected."
            });
        }

        booking.Status = BookingStatus.Cancelled;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpPut("{id}/cancel")]
    [Authorize(Roles = "Customer,Admin")]
    public async Task<IActionResult> CancelBooking(int id)
    {
        var booking = await _context.Bookings.FindAsync(id);

        if (booking == null)
        {
            return NotFound(new
            {
                message = "Booking not found."
            });
        }

        if (_currentUser.IsInRole("Customer") &&
            booking.CustomerId != CurrentUserId)
        {
            return Forbid();
        }

        if (booking.CheckoutId != null)
            return Conflict(new { message = "Verifică plata înainte de anulare. Rezervările plătite necesită rambursare." });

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
