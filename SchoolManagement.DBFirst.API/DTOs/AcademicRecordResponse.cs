
namespace SchoolManagement.DBFirst.API.DTOs
{
    public class AcademicRecordResponse
    {
        public int RecordId { get; set; }

        public int StudentId { get; set; }

        public string StudentName { get; set; } = string.Empty;

        public string Subject { get; set; } = string.Empty;

        public string AssessmentName { get; set; } = string.Empty;

        public decimal MarksObtained { get; set; }

        public decimal MaximumMarks { get; set; }

        public string AcademicYear { get; set; } = string.Empty;

        public string? Remarks { get; set; }

        public string CreatedByName { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
}
