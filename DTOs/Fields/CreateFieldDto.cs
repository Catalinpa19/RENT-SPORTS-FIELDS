
using SportBook.Api.Models;
using System.ComponentModel.DataAnnotations;

namespace SportBook.Api.DTOs.Fields;

public class CreateFieldDto
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [EnumDataType(typeof(SportType))]
    public SportType Sport { get; set; }

    [Required]
    [StringLength(200)]
    public string Location { get; set; } = string.Empty;

    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Range(0.01, 100000)]
    public decimal PricePerHour { get; set; }

    [Required]
    public int OwnerId { get; set; }
}
