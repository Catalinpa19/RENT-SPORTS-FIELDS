
using System.ComponentModel.DataAnnotations;
using SportBook.Api.Models;

namespace SportBook.Api.DTOs.Admin;

public class UpdateUserRoleDto
{
    public bool ReviewRequest { get; set; }
    [System.Text.Json.Serialization.JsonRequired]
    [EnumDataType(typeof(UserRole))]
    public UserRole Role { get; set; }
}
