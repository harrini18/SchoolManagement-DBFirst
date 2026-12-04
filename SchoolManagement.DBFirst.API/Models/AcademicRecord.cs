using System;
using System.Collections.Generic;

namespace SchoolManagement.DBFirst.API.Models;

public partial class AcademicRecord
{
    public int RecordId { get; set; }

    public int StudentId { get; set; }

    public string Subject { get; set; } = null!;

    public string AssessmentName { get; set; } = null!;

    public decimal MarksObtained { get; set; }

    public decimal MaximumMarks { get; set; }

    public string AcademicYear { get; set; } = null!;

    public string? Remarks { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int CreatedByUserId { get; set; }

    public virtual User CreatedByUser { get; set; } = null!;

    public virtual StudentRecord Student { get; set; } = null!;
}
