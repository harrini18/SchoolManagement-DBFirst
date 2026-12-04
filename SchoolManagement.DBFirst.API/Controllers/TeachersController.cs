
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
[Authorize(Roles = "Admin")]
public class TeachersController : ControllerBase
{
    private readonly SchoolManagementContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;

    public TeachersController(
        SchoolManagementContext context,
        IPasswordHasher<User> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    // GET: api/teachers
    // Returns both active and inactive teachers.
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TeacherResponse>>> GetTeachers()
    {
        var teachers = await _context.TeacherRecords
            .AsNoTracking()
            .Where(t => t.User.Role == "Teacher")
            .Select(t => new TeacherResponse
            {
                TeacherId = t.TeacherId,
                Name = t.User.Name,
                Dob = t.User.Dob,
                Email = t.User.Email,
                EmployeeNumber = t.EmployeeNumber,
                Subject = t.Subject,
                IsActive = t.User.IsActive
            })
            .ToListAsync();

        return Ok(teachers);
    }

    // GET: api/teachers/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<TeacherResponse>> GetTeacherById(int id)
    {
        var teacher = await _context.TeacherRecords
            .AsNoTracking()
            .Where(t =>
                t.TeacherId == id &&
                t.User.Role == "Teacher")
            .Select(t => new TeacherResponse
            {
                TeacherId = t.TeacherId,
                Name = t.User.Name,
                Dob = t.User.Dob,
                Email = t.User.Email,
                EmployeeNumber = t.EmployeeNumber,
                Subject = t.Subject,
                IsActive = t.User.IsActive
            })
            .FirstOrDefaultAsync();

        if (teacher == null)
        {
            return NotFound(new
            {
                message = "Teacher not found."
            });
        }

        return Ok(teacher);
    }

    // POST: api/teachers
    [HttpPost]
    public async Task<ActionResult<TeacherResponse>> CreateTeacher(
        CreateTeacherRequest request)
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
        string employeeNumber = request.EmployeeNumber.Trim();
        string subject = request.Subject.Trim();

        bool emailExists = await _context.Users
            .AnyAsync(u => u.Email.ToLower() == email);

        if (emailExists)
        {
            return Conflict(new
            {
                message = "An account with this email already exists."
            });
        }

        bool employeeNumberExists = await _context.TeacherRecords
            .AnyAsync(t =>
                t.EmployeeNumber.ToLower() == employeeNumber.ToLower());

        if (employeeNumberExists)
        {
            return Conflict(new
            {
                message = "This employee number already exists."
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
                Role = "Teacher",
                IsActive = true
            };

            user.PasswordHash = _passwordHasher.HashPassword(
                user,
                request.Password
            );

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var teacherRecord = new TeacherRecord
            {
                UserId = user.UserId,
                EmployeeNumber = employeeNumber,
                Subject = subject
            };

            _context.TeacherRecords.Add(teacherRecord);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            var response = new TeacherResponse
            {
                TeacherId = teacherRecord.TeacherId,
                Name = user.Name,
                Dob = user.Dob,
                Email = user.Email,
                EmployeeNumber = teacherRecord.EmployeeNumber,
                Subject = teacherRecord.Subject,
                IsActive = user.IsActive
            };

            return CreatedAtAction(
                nameof(GetTeacherById),
                new { id = teacherRecord.TeacherId },
                response
            );
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();

            return Conflict(new
            {
                message = "The teacher could not be created. Check for duplicate email or employee number."
            });
        }
    }

    // PUT: api/teachers/1
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateTeacher(
        int id,
        UpdateTeacherRequest request)
    {
        if (request.Dob == default ||
            request.Dob > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            return BadRequest(new
            {
                message = "Please provide a valid date of birth."
            });
        }

        var teacher = await _context.TeacherRecords
            .Include(t => t.User)
            .FirstOrDefaultAsync(t =>
                t.TeacherId == id &&
                t.User.Role == "Teacher" &&
                t.User.IsActive);

        if (teacher == null)
        {
            return NotFound(new
            {
                message = "Active teacher not found."
            });
        }

        string name = request.Name.Trim();
        string email = request.Email.Trim().ToLowerInvariant();
        string employeeNumber = request.EmployeeNumber.Trim();
        string subject = request.Subject.Trim();

        bool emailExists = await _context.Users
            .AnyAsync(u =>
                u.Email.ToLower() == email &&
                u.UserId != teacher.UserId);

        if (emailExists)
        {
            return Conflict(new
            {
                message = "Another account already uses this email."
            });
        }

        bool employeeNumberExists = await _context.TeacherRecords
            .AnyAsync(t =>
                t.EmployeeNumber.ToLower() == employeeNumber.ToLower() &&
                t.TeacherId != id);

        if (employeeNumberExists)
        {
            return Conflict(new
            {
                message = "This employee number is already in use."
            });
        }

        teacher.User.Name = name;
        teacher.User.Dob = request.Dob;
        teacher.User.Email = email;
        teacher.EmployeeNumber = employeeNumber;
        teacher.Subject = subject;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/teachers/1
    // Soft delete: deactivate the account without removing its data.
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeactivateTeacher(int id)
    {
        var teacher = await _context.TeacherRecords
            .Include(t => t.User)
            .FirstOrDefaultAsync(t =>
                t.TeacherId == id &&
                t.User.Role == "Teacher" &&
                t.User.IsActive);

        if (teacher == null)
        {
            return NotFound(new
            {
                message = "Active teacher not found."
            });
        }

        teacher.User.IsActive = false;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Teacher account deactivated successfully."
        });
    }

    // PUT: api/teachers/1/reactivate
    // Restores the original teacher account.
    [HttpPut("{id:int}/reactivate")]
    public async Task<IActionResult> ReactivateTeacher(int id)
    {
        var teacher = await _context.TeacherRecords
            .Include(t => t.User)
            .FirstOrDefaultAsync(t =>
                t.TeacherId == id &&
                t.User.Role == "Teacher");

        if (teacher == null)
        {
            return NotFound(new
            {
                message = "Teacher profile not found."
            });
        }

        if (teacher.User.IsActive)
        {
            return Conflict(new
            {
                message = "This teacher account is already active."
            });
        }

        teacher.User.IsActive = true;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Teacher account reactivated successfully."
        });
    }

    // DELETE: api/teachers/1/permanent
    // Permanently removes the teacher profile.
    // Retains the User as an inactive audit identity for historical references.
    [HttpDelete("{id:int}/permanent")]
    public async Task<IActionResult> PermanentlyDeleteTeacher(int id)
    {
        var teacher = await _context.TeacherRecords
            .Include(t => t.User)
            .FirstOrDefaultAsync(t =>
                t.TeacherId == id &&
                t.User.Role == "Teacher");

        if (teacher == null)
        {
            return NotFound(new
            {
                message = "Teacher profile not found."
            });
        }

        teacher.User.IsActive = false;
        _context.TeacherRecords.Remove(teacher);

        try
        {
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Teacher profile permanently deleted. Historical academic records and review history have been preserved."
            });
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                message = "The teacher profile could not be deleted because it is referenced by other records."
            });
        }
    }
}
