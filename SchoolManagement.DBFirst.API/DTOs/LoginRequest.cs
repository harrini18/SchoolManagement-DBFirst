
using System.ComponentModel.DataAnnotations;

namespace SchoolManagement.DBFirst.API.DTOs;

public class LoginRequest
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8)]
    [RegularExpression(@".*\S.*", ErrorMessage = "Password cannot contain only spaces.")]
    public string Password { get; set; } = string.Empty;
}
