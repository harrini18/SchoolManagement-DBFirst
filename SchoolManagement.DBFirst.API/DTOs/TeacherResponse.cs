
namespace SchoolManagement.DBFirst.API.DTOs;

public class TeacherResponse
{
    public int TeacherId { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateOnly Dob { get; set; }

    public string Email { get; set; } = string.Empty;

    public string EmployeeNumber { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}
