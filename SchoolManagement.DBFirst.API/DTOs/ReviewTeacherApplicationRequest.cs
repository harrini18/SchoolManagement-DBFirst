
using System.ComponentModel.DataAnnotations;

namespace SchoolManagement.DBFirst.API.DTOs;

public class ReviewTeacherApplicationRequest
{
    [StringLength(500)]
    [RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Review notes cannot contain only spaces.")]
    public string? ReviewNotes { get; set; }
}
