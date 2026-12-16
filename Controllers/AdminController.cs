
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

    // GET: api/admin/users
    [HttpGet("users")]
    public async Task<ActionResult<IEnumerable<UserAdminDto>>> GetUsers()
    {
        var users = await _context.Users
            .AsNoTracking()
            .OrderBy(u => u.Id)
            .Select(u => new UserAdminDto
            {
                UserId = u.Id,
                FirstName = u.FirstName,
                LastName = u.LastName,
                Email = u.Email,
                Role = u.Role
            })
            .ToListAsync();

        return Ok(users);
    }

    // PUT: api/admin/users/5/role
    [HttpPut("users/{id}/role")]
    public async Task<IActionResult> UpdateUserRole(
        int id,
        UpdateUserRoleDto dto)
    {
        var user = await _context.Users.FindAsync(id);

        if (user == null)
            return NotFound(new { message = "User not found." });

        user.Role = dto.Role;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // GET: api/admin/statistics
    [HttpGet("statistics")]
    public async Task<IActionResult> GetStatistics()
    {
        var users = await _context.Users.CountAsync();
        var fields = await _context.Fields.CountAsync();
        var bookings = await _context.Bookings.CountAsync();

        var pendingBookings = await _context.Bookings
            .CountAsync(b => b.Status == BookingStatus.Pending);

        return Ok(new
        {
            users,
            fields,
            bookings,
            pendingBookings
        });
    }
}
