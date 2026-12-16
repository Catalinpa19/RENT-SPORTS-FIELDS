
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportBook.Api.Data;
using SportBook.Api.DTOs.Fields;
using SportBook.Api.Models;

namespace SportBook.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FieldsController : ControllerBase
{
    private readonly AppDbContext _context;

    public FieldsController(AppDbContext context)
    {
        _context = context;
    }

    
    [HttpGet]
    public async Task<ActionResult<IEnumerable<FieldDto>>> GetFields()
    {
        var fields = await _context.Fields
            .AsNoTracking()
            .Include(f => f.Owner)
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
    public async Task<ActionResult<FieldDto>> GetField(int id)
    {
        var field = await _context.Fields
            .AsNoTracking()
            .Include(f => f.Owner)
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
    public async Task<ActionResult<FieldDto>> CreateField(
        CreateFieldDto dto)
    {
        var ownerExists = await _context.Users
            .AnyAsync(u => u.Id == dto.OwnerId);

        if (!ownerExists)
            return BadRequest(new { message = "Owner does not exist." });

        var field = new Field
        {
            Name = dto.Name,
            Sport = dto.Sport,
            Location = dto.Location,
            Description = dto.Description,
            PricePerHour = dto.PricePerHour,
            OwnerId = dto.OwnerId
        };

        _context.Fields.Add(field);
        await _context.SaveChangesAsync();

        var createdField = await _context.Fields
            .AsNoTracking()
            .Include(f => f.Owner)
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
    public async Task<IActionResult> UpdateField(
        int id,
        UpdateFieldDto dto)
    {
        var field = await _context.Fields.FindAsync(id);

        if (field == null)
            return NotFound(new { message = "Field not found." });

        field.Name = dto.Name;
        field.Sport = dto.Sport;
        field.Location = dto.Location;
        field.Description = dto.Description;
        field.PricePerHour = dto.PricePerHour;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteField(int id)
    {
        var field = await _context.Fields
            .Include(f => f.Bookings)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (field == null)
            return NotFound(new { message = "Field not found." });

        if (field.Bookings.Any())
        {
            return Conflict(new
            {
                message = "Cannot delete a field that has bookings."
            });
        }

        _context.Fields.Remove(field);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
