using System;
using System.Collections.Generic;

namespace SchoolManagement.DBFirst.API.Models;

public partial class User
{
    public int UserId { get; set; }

    public string Name { get; set; } = null!;

    public DateOnly Dob { get; set; }

    public string Email { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string Role { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<AcademicRecord> AcademicRecords { get; set; } = new List<AcademicRecord>();

    public virtual StudentRecord? StudentRecord { get; set; }

    public virtual ICollection<TeacherApplication> TeacherApplications { get; set; } = new List<TeacherApplication>();

    public virtual TeacherRecord? TeacherRecord { get; set; }
}
