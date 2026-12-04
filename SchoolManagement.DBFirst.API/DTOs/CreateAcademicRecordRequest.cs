
using System.ComponentModel.DataAnnotations;

namespace SchoolManagement.DBFirst.API.DTOs
{
    public class CreateAcademicRecordRequest
    {
        [Required]
        [Range(1, int.MaxValue)]
        public int StudentId { get; set; }

        [Required]
        [StringLength(100)]
        [RegularExpression(@".*\S.*", ErrorMessage = "Subject cannot contain only spaces.")]
        public string Subject { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        [RegularExpression(@".*\S.*", ErrorMessage = "Assessment name cannot contain only spaces.")]
        public string AssessmentName { get; set; } = string.Empty;

        [Range(0, 999.99)]
        public decimal MarksObtained { get; set; }

        [Range(0.01, 999.99)]
        public decimal MaximumMarks { get; set; }

        [Required]
        [StringLength(20)]
        [RegularExpression(@".*\S.*", ErrorMessage = "Academic year cannot contain only spaces.")]
        public string AcademicYear { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Remarks { get; set; }
    }
}
