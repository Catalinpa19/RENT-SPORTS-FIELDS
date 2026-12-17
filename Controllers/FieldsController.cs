
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportBook.Api.Data;
using SportBook.Api.DTOs.Fields;
using SportBook.Api.Models;
using SportBook.Api.Services;

namespace SportBook.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FieldsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public FieldsController(AppDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<FieldDto>>> GetFields()
    {
        var fields = await _context.Fields
            .AsNoTracking()
            .Select(f => new FieldDto
            {
                Id = f.Id,
                Name = f.Name,
                Sport = f.Sport.ToString(),
                Location = f.Location,
                Description = f.Description,
                PricePerHour = f.PricePerHour,
                OwnerId = f.OwnerId,
                OwnerName = f.Owner.FirstName + " " + f.Owner.LastName
            })
            .ToListAsync();

        return Ok(fields);
    }

    [HttpGet("{id}")]
    [AllowAnonymous]
    public async Task<ActionResult<FieldDto>> GetField(int id)
    {
        var field = await _context.Fields
            .AsNoTracking()
            .Where(f => f.Id == id)
            .Select(f => new FieldDto
            {
                Id = f.Id,
                Name = f.Name,
                Sport = f.Sport.ToString(),
                Location = f.Location,
                Description = f.Description,
                PricePerHour = f.PricePerHour,
                OwnerId = f.OwnerId,
                OwnerName = f.Owner.FirstName + " " + f.Owner.LastName
            })
            .FirstOrDefaultAsync();

        if (field == null)
            return NotFound(new { message = "Field not found." });

        return Ok(field);
    }

    [HttpPost]
    [Authorize(Roles = "Owner")]
    public async Task<ActionResult<FieldDto>> CreateField(CreateFieldDto dto)
    {
        var field = new Field
        {
            Name = dto.Name.Trim(),
            Sport = dto.Sport,
            Location = dto.Location.Trim(),
            Description = dto.Description.Trim(),
            PricePerHour = dto.PricePerHour,
            OwnerId = _currentUser.UserId
        };

        _context.Fields.Add(field);
        await _context.SaveChangesAsync();

        var createdField = await _context.Fields
            .AsNoTracking()
            .Where(f => f.Id == field.Id)
            .Select(f => new FieldDto
            {
                Id = f.Id,
                Name = f.Name,
                Sport = f.Sport.ToString(),
                Location = f.Location,
                Description = f.Description,
                PricePerHour = f.PricePerHour,
                OwnerId = f.OwnerId,
                OwnerName = f.Owner.FirstName + " " + f.Owner.LastName
            })
            .FirstAsync();

        return CreatedAtAction(
            nameof(GetField),
            new { id = field.Id },
            createdField);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Owner,Admin")]
    public async Task<IActionResult> UpdateField(int id, UpdateFieldDto dto)
    {
        var field = await _context.Fields.FindAsync(id);

        if (field == null)
            return NotFound(new { message = "Field not found." });

        var isAdmin = _currentUser.IsInRole("Admin");
        var isOwner = field.OwnerId == _currentUser.UserId;

        if (!isAdmin && !isOwner)
            return Forbid();

        field.Name = dto.Name.Trim();
        field.Sport = dto.Sport;
        field.Location = dto.Location.Trim();
        field.Description = dto.Description.Trim();
        field.PricePerHour = dto.PricePerHour;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Owner,Admin")]
    public async Task<IActionResult> DeleteField(int id)
    {
        var field = await _context.Fields
            .Include(f => f.Bookings)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (field == null)
            return NotFound(new { message = "Field not found." });

        var isAdmin = _currentUser.IsInRole("Admin");
        var isOwner = field.OwnerId == _currentUser.UserId;

        if (!isAdmin && !isOwner)
            return Forbid();

        if (field.Bookings.Any())
            return Conflict(new
            {
                message = "Cannot delete a field that has bookings."
            });

        _context.Fields.Remove(field);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
