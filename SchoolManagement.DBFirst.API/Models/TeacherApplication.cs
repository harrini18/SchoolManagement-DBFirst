using System;
using System.Collections.Generic;

namespace SchoolManagement.DBFirst.API.Models;

public partial class TeacherApplication
{
    public int ApplicationId { get; set; }

    public string Name { get; set; } = null!;

    public DateOnly Dob { get; set; }

    public string Email { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string EmployeeNumber { get; set; } = null!;

    public string Subject { get; set; } = null!;

    public string Status { get; set; } = null!;

    public DateTime SubmittedAt { get; set; }

    public int? ReviewedByUserId { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public string? ReviewNotes { get; set; }

    public virtual User? ReviewedByUser { get; set; }
}
