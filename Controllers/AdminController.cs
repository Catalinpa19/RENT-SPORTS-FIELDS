
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportBook.Api.Data;
using SportBook.Api.DTOs.Admin;
using SportBook.Api.Models;

namespace SportBook.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _context;

    public AdminController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("users")]
    public async Task<ActionResult<IEnumerable<UserAdminDto>>> GetUsers()
    {
        var users = await _context.Users
            .AsNoTracking()
            .OrderBy(u => u.Id)
            .Select(u => new UserAdminDto
            {
                UserId = u.Id,
                OwnerRequest = u.OwnerRequest.ToString(),
                FirstName = u.FirstName,
                LastName = u.LastName,
                Email = u.Email,
                Role = u.Role
            })
            .ToListAsync();

        return Ok(users);
    }

    [HttpPut("users/{id}/role")]
    public async Task<IActionResult> UpdateUserRole(
        int id,
        UpdateUserRoleDto dto)
    {
        if (!Enum.IsDefined(typeof(UserRole), dto.Role))
            return BadRequest(new { message = "Invalid user role." });

        if (User.FindFirstValue(ClaimTypes.NameIdentifier) == id.ToString())
            return Conflict(new { message = "Nu poți modifica propriul rol." });
        await using var tx = await _context.Database.BeginTransactionAsync();
        await _context.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(-2, 1)");
        var user = await _context.Users.FindAsync(id);

        if (user == null)
            return NotFound(new { message = "User not found." });

        if (user.Role == UserRole.Admin && dto.Role != UserRole.Admin)
        {
            var adminCount = await _context.Users
                .CountAsync(u => u.Role == UserRole.Admin);

            if (adminCount <= 1)
                return Conflict(new
                {
                    message = "The last administrator cannot be demoted."
                });
        }

        if (dto.ReviewRequest && (user.OwnerRequest != OwnerRequestState.Pending ||
            dto.Role is not (UserRole.Customer or UserRole.Owner)))
            return Conflict(new { message = "Cererea nu mai este disponibilă." });
        if (user.Role != dto.Role && await _context.Fields.AnyAsync(f => f.OwnerId == id))
            return Conflict(new { message = "Acest proprietar are terenuri în administrare." });
        if (user.Role != dto.Role && await _context.Bookings.AnyAsync(b =>
            b.CustomerId == id && b.Status != BookingStatus.Cancelled && b.EndsAt > DateTime.UtcNow))
            return Conflict(new { message = "Clientul are rezervări active. Finalizează-le înainte de schimbarea rolului." });
        user.OwnerRequest = dto.ReviewRequest && dto.Role == UserRole.Customer
            ? OwnerRequestState.Rejected : OwnerRequestState.None;
        user.Role = dto.Role;
        await _context.SaveChangesAsync();
        await tx.CommitAsync();

        return NoContent();
    }

    [HttpGet("statistics")]
    public async Task<IActionResult> GetStatistics()
    {
        var users = await _context.Users.CountAsync();
        var customers = await _context.Users.CountAsync(
            u => u.Role == UserRole.Customer);
        var owners = await _context.Users.CountAsync(
            u => u.Role == UserRole.Owner);
        var admins = await _context.Users.CountAsync(
            u => u.Role == UserRole.Admin);
        var fields = await _context.Fields.CountAsync();
        var bookings = await _context.Bookings.CountAsync();
        var pendingBookings = await _context.Bookings.CountAsync(
            b => b.Status == BookingStatus.Pending);
        var confirmedBookings = await _context.Bookings.CountAsync(
            b => b.Status == BookingStatus.Confirmed);

        return Ok(new
        {
            users,
            customers,
            owners,
            admins,
            fields,
            bookings,
            pendingBookings,
            confirmedBookings
        });
    }
}
