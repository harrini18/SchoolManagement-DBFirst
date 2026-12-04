using System;
using System.Collections.Generic;

namespace SchoolManagement.DBFirst.API.Models;

public partial class TeacherRecord
{
    public int TeacherId { get; set; }

    public int UserId { get; set; }

    public string EmployeeNumber { get; set; } = null!;

    public string Subject { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
