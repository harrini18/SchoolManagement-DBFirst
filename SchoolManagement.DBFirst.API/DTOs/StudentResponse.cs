
namespace SchoolManagement.DBFirst.API.DTOs;

public class StudentResponse
{
    public int StudentId { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateOnly Dob { get; set; }

    public string Email { get; set; } = string.Empty;

    public string AdmissionNumber { get; set; } = string.Empty;

    public string Class { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}
