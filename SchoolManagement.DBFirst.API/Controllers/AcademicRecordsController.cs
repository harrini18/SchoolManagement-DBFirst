
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.DBFirst.API.Data;
using SchoolManagement.DBFirst.API.DTOs;
using SchoolManagement.DBFirst.API.Models;

namespace SchoolManagement.DBFirst.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AcademicRecordsController : ControllerBase
    {
        private readonly SchoolManagementContext _context;

        public AcademicRecordsController(SchoolManagementContext context)
        {
            _context = context;
        }

        // GET: api/AcademicRecords
        [HttpGet]
        [Authorize(Roles = "Admin,Teacher,Student")]
        public async Task<IActionResult> GetAll()
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized();

            var query = _context.AcademicRecords
                .Include(r => r.Student)
                    .ThenInclude(s => s.User)
                .Include(r => r.CreatedByUser)
                .Where(r => r.Student.User.IsActive);

            if (User.IsInRole("Student"))
            {
                query = query.Where(r => r.Student.UserId == userId);
            }
            else if (User.IsInRole("Teacher"))
            {
                query = query.Where(r => r.CreatedByUserId == userId);
            }

            var records = await query
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return Ok(records.Select(MapRecord));
        }

        // GET: api/AcademicRecords/5
        [HttpGet("{id:int}")]
        [Authorize(Roles = "Admin,Teacher,Student")]
        public async Task<IActionResult> GetById(int id)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized();

            var record = await _context.AcademicRecords
                .Include(r => r.Student)
                    .ThenInclude(s => s.User)
                .Include(r => r.CreatedByUser)
                .FirstOrDefaultAsync(r => r.RecordId == id);

            if (record == null || !record.Student.User.IsActive)
                return NotFound();

            if (User.IsInRole("Student") &&
                record.Student.UserId != userId)
            {
                return NotFound();
            }

            if (User.IsInRole("Teacher") &&
                record.CreatedByUserId != userId)
            {
                return NotFound();
            }

            return Ok(MapRecord(record));
        }

        // POST: api/AcademicRecords
        [HttpPost]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Create(
            CreateAcademicRecordRequest request)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized();

            if (request.MarksObtained > request.MaximumMarks ||
                request.MaximumMarks <= 0)
            {
                return BadRequest(
                    "Marks obtained cannot exceed maximum marks."
                );
            }

            var student = await _context.StudentRecords
                .Include(s => s.User)
                .FirstOrDefaultAsync(s =>
                    s.StudentId == request.StudentId &&
                    s.User.Role == "Student" &&
                    s.User.IsActive);

            if (student == null)
            {
                return BadRequest(
                    "The selected active student does not exist."
                );
            }

            var record = new AcademicRecord
            {
                StudentId = request.StudentId,
                Subject = request.Subject.Trim(),
                AssessmentName = request.AssessmentName.Trim(),
                MarksObtained = request.MarksObtained,
                MaximumMarks = request.MaximumMarks,
                AcademicYear = request.AcademicYear.Trim(),
                Remarks = request.Remarks?.Trim(),
                CreatedByUserId = userId
            };

            _context.AcademicRecords.Add(record);
            await _context.SaveChangesAsync();

            var savedRecord = await _context.AcademicRecords
                .Include(r => r.Student)
                    .ThenInclude(s => s.User)
                .Include(r => r.CreatedByUser)
                .FirstAsync(r => r.RecordId == record.RecordId);

            return CreatedAtAction(
                nameof(GetById),
                new { id = record.RecordId },
                MapRecord(savedRecord)
            );
        }

        // PUT: api/AcademicRecords/5
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Update(
            int id,
            UpdateAcademicRecordRequest request)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized();

            var record = await _context.AcademicRecords
                .Include(r => r.Student)
                    .ThenInclude(s => s.User)
                .Include(r => r.CreatedByUser)
                .FirstOrDefaultAsync(r => r.RecordId == id);

            if (record == null || !record.Student.User.IsActive)
                return NotFound();

            if (User.IsInRole("Teacher") &&
                record.CreatedByUserId != userId)
            {
                return Forbid();
            }

            if (request.MarksObtained > request.MaximumMarks ||
                request.MaximumMarks <= 0)
            {
                return BadRequest(
                    "Marks obtained cannot exceed maximum marks."
                );
            }

            record.Subject = request.Subject.Trim();
            record.AssessmentName = request.AssessmentName.Trim();
            record.MarksObtained = request.MarksObtained;
            record.MaximumMarks = request.MaximumMarks;
            record.AcademicYear = request.AcademicYear.Trim();
            record.Remarks = request.Remarks?.Trim();
            record.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(MapRecord(record));
        }

        // DELETE: api/AcademicRecords/5
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Delete(int id)
        {
            if (!TryGetCurrentUserId(out int userId))
                return Unauthorized();

            var record = await _context.AcademicRecords
                .Include(r => r.Student)
                    .ThenInclude(s => s.User)
                .FirstOrDefaultAsync(r => r.RecordId == id);

            if (record == null || !record.Student.User.IsActive)
                return NotFound();

            if (User.IsInRole("Teacher") &&
                record.CreatedByUserId != userId)
            {
                return Forbid();
            }

            _context.AcademicRecords.Remove(record);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Academic record deleted successfully."
            });
        }

        // Get the authenticated user's database ID from JWT
        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out userId
            );
        }

        // Convert database entity into safe API response
        private static AcademicRecordResponse MapRecord(
            AcademicRecord record)
        {
            return new AcademicRecordResponse
            {
                RecordId = record.RecordId,
                StudentId = record.StudentId,
                StudentName = record.Student.User.Name,
                Subject = record.Subject,
                AssessmentName = record.AssessmentName,
                MarksObtained = record.MarksObtained,
                MaximumMarks = record.MaximumMarks,
                AcademicYear = record.AcademicYear,
                Remarks = record.Remarks,
                CreatedByName = record.CreatedByUser.Name,
                CreatedAt = record.CreatedAt,
                UpdatedAt = record.UpdatedAt
            };
        }
    }
}
