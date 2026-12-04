
namespace SchoolManagement.DBFirst.API.DTOs;

public class TeacherApplicationResponse
{
    public int ApplicationId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateOnly Dob { get; set; }
    public string Email { get; set; } = string.Empty;
    public string EmployeeNumber { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
}
