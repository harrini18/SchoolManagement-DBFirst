using System;
using System.Collections.Generic;

namespace SchoolManagement.DBFirst.API.Models;

public partial class StudentRecord
{
    public int StudentId { get; set; }

    public int UserId { get; set; }

    public string AdmissionNumber { get; set; } = null!;

    public string Class { get; set; } = null!;

    public virtual ICollection<AcademicRecord> AcademicRecords { get; set; } = new List<AcademicRecord>();

    public virtual User User { get; set; } = null!;
}
