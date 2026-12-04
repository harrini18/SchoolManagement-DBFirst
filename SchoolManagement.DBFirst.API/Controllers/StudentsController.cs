
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.DBFirst.API.Data;
using SchoolManagement.DBFirst.API.DTOs;
using SchoolManagement.DBFirst.API.Models;

namespace SchoolManagement.DBFirst.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StudentsController : ControllerBase
{
    private readonly SchoolManagementContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;

    public StudentsController(
        SchoolManagementContext context,
        IPasswordHasher<User> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    // GET: api/students
    // Only Admin and Teacher can view all students.
    [HttpGet]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<ActionResult<IEnumerable<StudentResponse>>> GetStudents()
    {
        var students = await _context.StudentRecords
            .AsNoTracking()
            .Where(s => s.User.Role == "Student" && s.User.IsActive)
            .Select(s => new StudentResponse
            {
                StudentId = s.StudentId,
                Name = s.User.Name,
                Dob = s.User.Dob,
                Email = s.User.Email,
                AdmissionNumber = s.AdmissionNumber,
                Class = s.Class,
                IsActive = s.User.IsActive
            })
            .ToListAsync();

        return Ok(students);
    }

    // GET: api/students/me
    // A Student can view only their own profile.
    [HttpGet("me")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<StudentResponse>> GetMyProfile()
    {
        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier
        );

        if (!int.TryParse(userIdValue, out int userId))
        {
            return Unauthorized();
        }

        var student = await _context.StudentRecords
            .AsNoTracking()
            .Where(s =>
                s.UserId == userId &&
                s.User.Role == "Student" &&
                s.User.IsActive)
            .Select(s => new StudentResponse
            {
                StudentId = s.StudentId,
                Name = s.User.Name,
                Dob = s.User.Dob,
                Email = s.User.Email,
                AdmissionNumber = s.AdmissionNumber,
                Class = s.Class,
                IsActive = s.User.IsActive
            })
            .FirstOrDefaultAsync();

        if (student == null)
        {
            return NotFound(new
            {
                message = "Student profile not found."
            });
        }

        return Ok(student);
    }

    // GET: api/students/1
    // Only Admin and Teacher can access a student by ID.
    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<ActionResult<StudentResponse>> GetStudentById(int id)
    {
        var student = await _context.StudentRecords
            .AsNoTracking()
            .Where(s =>
                s.StudentId == id &&
                s.User.Role == "Student" &&
                s.User.IsActive)
            .Select(s => new StudentResponse
            {
                StudentId = s.StudentId,
                Name = s.User.Name,
                Dob = s.User.Dob,
                Email = s.User.Email,
                AdmissionNumber = s.AdmissionNumber,
                Class = s.Class,
                IsActive = s.User.IsActive
            })
            .FirstOrDefaultAsync();

        if (student == null)
        {
            return NotFound(new
            {
                message = "Student not found."
            });
        }

        return Ok(student);
    }

    // POST: api/students
    // Public registration always creates a Student account.
    [HttpPost]
    [AllowAnonymous]
    public async Task<ActionResult<StudentResponse>> CreateStudent(
        CreateStudentRequest request)
    {
        if (request.Dob == default ||
            request.Dob > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            return BadRequest(new
            {
                message = "Please provide a valid date of birth."
            });
        }

        string name = request.Name.Trim();
        string email = request.Email.Trim().ToLowerInvariant();
        string admissionNumber = request.AdmissionNumber.Trim();
        string studentClass = request.Class.Trim();

        bool emailExists = await _context.Users
            .AnyAsync(u => u.Email.ToLower() == email);

        if (emailExists)
        {
            return Conflict(new
            {
                message = "An account with this email already exists."
            });
        }

        bool admissionNumberExists = await _context.StudentRecords
            .AnyAsync(s =>
                s.AdmissionNumber.ToLower() ==
                admissionNumber.ToLower());

        if (admissionNumberExists)
        {
            return Conflict(new
            {
                message = "This admission number already exists."
            });
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            var user = new User
            {
                Name = name,
                Dob = request.Dob,
                Email = email,
                Role = "Student",
                IsActive = true
            };

            user.PasswordHash = _passwordHasher.HashPassword(
                user,
                request.Password
            );

            _context.Users.Add(user);

            await _context.SaveChangesAsync();

            var studentRecord = new StudentRecord
            {
                UserId = user.UserId,
                AdmissionNumber = admissionNumber,
                Class = studentClass
            };

            _context.StudentRecords.Add(studentRecord);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            var response = new StudentResponse
            {
                StudentId = studentRecord.StudentId,
                Name = user.Name,
                Dob = user.Dob,
                Email = user.Email,
                AdmissionNumber = studentRecord.AdmissionNumber,
                Class = studentRecord.Class,
                IsActive = user.IsActive
            };

            return CreatedAtAction(
                nameof(GetStudentById),
                new { id = studentRecord.StudentId },
                response
            );
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();

            return Conflict(new
            {
                message = "The student could not be created. Check for duplicate email or admission number."
            });
        }
    }

    // PUT: api/students/1
    // Only Admin can update student accounts.
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateStudent(
        int id,
        UpdateStudentRequest request)
    {
        if (request.Dob == default ||
            request.Dob > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            return BadRequest(new
            {
                message = "Please provide a valid date of birth."
            });
        }

        var student = await _context.StudentRecords
            .Include(s => s.User)
            .FirstOrDefaultAsync(s =>
                s.StudentId == id &&
                s.User.Role == "Student" &&
                s.User.IsActive);

        if (student == null)
        {
            return NotFound(new
            {
                message = "Student not found."
            });
        }

        string name = request.Name.Trim();
        string email = request.Email.Trim().ToLowerInvariant();
        string admissionNumber = request.AdmissionNumber.Trim();
        string studentClass = request.Class.Trim();

        bool emailExists = await _context.Users
            .AnyAsync(u =>
                u.Email.ToLower() == email &&
                u.UserId != student.UserId);

        if (emailExists)
        {
            return Conflict(new
            {
                message = "Another account already uses this email."
            });
        }

        bool admissionNumberExists = await _context.StudentRecords
            .AnyAsync(s =>
                s.AdmissionNumber.ToLower() ==
                    admissionNumber.ToLower() &&
                s.StudentId != id);

        if (admissionNumberExists)
        {
            return Conflict(new
            {
                message = "This admission number is already in use."
            });
        }

        student.User.Name = name;
        student.User.Dob = request.Dob;
        student.User.Email = email;

        student.AdmissionNumber = admissionNumber;
        student.Class = studentClass;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/students/1
    // Only Admin can deactivate student accounts.
    // Soft delete preserves the student's records.
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeactivateStudent(int id)
    {
        var student = await _context.StudentRecords
            .Include(s => s.User)
            .FirstOrDefaultAsync(s =>
                s.StudentId == id &&
                s.User.Role == "Student" &&
                s.User.IsActive);

        if (student == null)
        {
            return NotFound(new
            {
                message = "Active student not found."
            });
        }

        student.User.IsActive = false;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Student account deactivated successfully."
        });
    }
}
