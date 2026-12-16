
using System.ComponentModel.DataAnnotations;
using SportBook.Api.Models;

namespace SportBook.Api.DTOs.Admin;

public class UpdateUserRoleDto
{
    [EnumDataType(typeof(UserRole))]
    public UserRole Role { get; set; }
}
