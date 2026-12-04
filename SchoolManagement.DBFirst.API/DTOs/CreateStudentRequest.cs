
using System.ComponentModel.DataAnnotations;

namespace SchoolManagement.DBFirst.API.DTOs;

public class CreateStudentRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    [RegularExpression(@".*\S.*", ErrorMessage = "Name cannot contain only spaces.")]
    public string Name { get; set; } = string.Empty;

    [Required]
    public DateOnly Dob { get; set; }

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8)]
    [RegularExpression(@".*\S.*", ErrorMessage = "Password cannot contain only spaces.")]
    public string Password { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    [RegularExpression(@".*\S.*", ErrorMessage = "Admission number cannot contain only spaces.")]
    public string AdmissionNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    [RegularExpression(@".*\S.*", ErrorMessage = "Class cannot contain only spaces.")]
    public string Class { get; set; } = string.Empty;
}
