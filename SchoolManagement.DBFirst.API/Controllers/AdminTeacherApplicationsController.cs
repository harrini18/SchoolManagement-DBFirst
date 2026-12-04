
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.DBFirst.API.Data;
using SchoolManagement.DBFirst.API.DTOs;
using SchoolManagement.DBFirst.API.Models;

namespace SchoolManagement.DBFirst.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminTeacherApplicationsController : ControllerBase
{
    private readonly SchoolManagementContext _context;

    public AdminTeacherApplicationsController(
        SchoolManagementContext context)
    {
        _context = context;
    }

    private bool TryGetAdminUserId(out int adminUserId)
    {
        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier
        );

        return int.TryParse(userIdValue, out adminUserId);
    }

    // GET: api/AdminTeacherApplications
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TeacherApplicationResponse>>>
        GetPendingApplications()
    {
        var applications = await _context.TeacherApplications
            .AsNoTracking()
            .Where(a => a.Status == "Pending")
            .OrderBy(a => a.SubmittedAt)
            .Select(a => new TeacherApplicationResponse
            {
                ApplicationId = a.ApplicationId,
                Name = a.Name,
                Dob = a.Dob,
                Email = a.Email,
                EmployeeNumber = a.EmployeeNumber,
                Subject = a.Subject,
                Status = a.Status,
                SubmittedAt = a.SubmittedAt
            })
            .ToListAsync();

        return Ok(applications);
    }

    // GET: api/AdminTeacherApplications/on-hold
    [HttpGet("on-hold")]
    public async Task<ActionResult<IEnumerable<TeacherApplicationResponse>>>
        GetOnHoldApplications()
    {
        var applications = await _context.TeacherApplications
            .AsNoTracking()
            .Where(a => a.Status == "OnHold")
            .OrderBy(a => a.SubmittedAt)
            .Select(a => new TeacherApplicationResponse
            {
                ApplicationId = a.ApplicationId,
                Name = a.Name,
                Dob = a.Dob,
                Email = a.Email,
                EmployeeNumber = a.EmployeeNumber,
                Subject = a.Subject,
                Status = a.Status,
                SubmittedAt = a.SubmittedAt
            })
            .ToListAsync();

        return Ok(applications);
    }

    // GET: api/AdminTeacherApplications/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<TeacherApplicationResponse>>
        GetApplicationById(int id)
    {
        var application = await _context.TeacherApplications
            .AsNoTracking()
            .Where(a => a.ApplicationId == id)
            .Select(a => new TeacherApplicationResponse
            {
                ApplicationId = a.ApplicationId,
                Name = a.Name,
                Dob = a.Dob,
                Email = a.Email,
                EmployeeNumber = a.EmployeeNumber,
                Subject = a.Subject,
                Status = a.Status,
                SubmittedAt = a.SubmittedAt
            })
            .FirstOrDefaultAsync();

        if (application == null)
        {
            return NotFound(new
            {
                message = "Teacher application not found."
            });
        }

        return Ok(application);
    }

    // PUT: api/AdminTeacherApplications/1/hold
    [HttpPut("{id:int}/hold")]
    public async Task<IActionResult> HoldApplication(
        int id,
        ReviewTeacherApplicationRequest request)
    {
        if (!TryGetAdminUserId(out int adminUserId))
        {
            return Unauthorized(new
            {
                message = "Unable to identify the authenticated Admin."
            });
        }

        var application = await _context.TeacherApplications
            .FirstOrDefaultAsync(a => a.ApplicationId == id);

        if (application == null)
        {
            return NotFound(new
            {
                message = "Teacher application not found."
            });
        }

        if (application.Status != "Pending")
        {
            return Conflict(new
            {
                message = "Only pending applications can be put on hold."
            });
        }

        application.Status = "OnHold";
        application.ReviewedAt = DateTime.UtcNow;
        application.ReviewNotes = request.ReviewNotes?.Trim();
        application.ReviewedByUserId = adminUserId;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Teacher application placed on hold successfully.",
            applicationId = application.ApplicationId,
            status = application.Status,
            reviewedByUserId = adminUserId
        });
    }

    // PUT: api/AdminTeacherApplications/1/resume
    [HttpPut("{id:int}/resume")]
    public async Task<IActionResult> ResumeApplication(int id)
    {
        if (!TryGetAdminUserId(out int adminUserId))
        {
            return Unauthorized(new
            {
                message = "Unable to identify the authenticated Admin."
            });
        }

        var application = await _context.TeacherApplications
            .FirstOrDefaultAsync(a => a.ApplicationId == id);

        if (application == null)
        {
            return NotFound(new
            {
                message = "Teacher application not found."
            });
        }

        if (application.Status != "OnHold")
        {
            return Conflict(new
            {
                message = "Only applications on hold can be resumed."
            });
        }

        application.Status = "Pending";
        application.ReviewedAt = null;
        application.ReviewedByUserId = null;
        application.ReviewNotes = null;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Teacher application returned to Pending successfully.",
            applicationId = application.ApplicationId,
            status = application.Status,
            resumedByUserId = adminUserId
        });
    }

    // PUT: api/AdminTeacherApplications/1/approve
    [HttpPut("{id:int}/approve")]
    public async Task<IActionResult> ApproveApplication(
        int id,
        ReviewTeacherApplicationRequest request)
    {
        if (!TryGetAdminUserId(out int adminUserId))
        {
            return Unauthorized(new
            {
                message = "Unable to identify the authenticated Admin."
            });
        }

        var application = await _context.TeacherApplications
            .FirstOrDefaultAsync(a => a.ApplicationId == id);

        if (application == null)
        {
            return NotFound(new
            {
                message = "Teacher application not found."
            });
        }

        if (application.Status != "Pending" &&
            application.Status != "OnHold")
        {
            return Conflict(new
            {
                message = "This application has already been reviewed."
            });
        }

        bool emailExists = await _context.Users
            .AnyAsync(u => u.Email == application.Email);

        if (emailExists)
        {
            return Conflict(new
            {
                message = "An account with this email already exists."
            });
        }

        bool employeeNumberExists = await _context.TeacherRecords
            .AnyAsync(t =>
                t.EmployeeNumber == application.EmployeeNumber);

        if (employeeNumberExists)
        {
            return Conflict(new
            {
                message = "This employee number is already assigned."
            });
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            var user = new User
            {
                Name = application.Name,
                Dob = application.Dob,
                Email = application.Email,
                PasswordHash = application.PasswordHash,
                Role = "Teacher",
                IsActive = true
            };

            _context.Users.Add(user);

            await _context.SaveChangesAsync();

            var teacherRecord = new TeacherRecord
            {
                UserId = user.UserId,
                EmployeeNumber = application.EmployeeNumber,
                Subject = application.Subject
            };

            _context.TeacherRecords.Add(teacherRecord);

            await _context.SaveChangesAsync();

            application.Status = "Approved";
            application.ReviewedAt = DateTime.UtcNow;
            application.ReviewNotes = request.ReviewNotes?.Trim();
            application.ReviewedByUserId = adminUserId;

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return Ok(new
            {
                message = "Teacher application approved successfully. Teacher account created.",
                teacherId = teacherRecord.TeacherId,
                userId = user.UserId,
                name = user.Name,
                email = user.Email,
                role = user.Role,
                reviewedByUserId = adminUserId
            });
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();

            return Conflict(new
            {
                message = "The application could not be approved. Check whether the email or employee number is already in use."
            });
        }
    }

    // PUT: api/AdminTeacherApplications/1/reject
    [HttpPut("{id:int}/reject")]
    public async Task<IActionResult> RejectApplication(
        int id,
        ReviewTeacherApplicationRequest request)
    {
        if (!TryGetAdminUserId(out int adminUserId))
        {
            return Unauthorized(new
            {
                message = "Unable to identify the authenticated Admin."
            });
        }

        var application = await _context.TeacherApplications
            .FirstOrDefaultAsync(a => a.ApplicationId == id);

        if (application == null)
        {
            return NotFound(new
            {
                message = "Teacher application not found."
            });
        }

        if (application.Status != "Pending" &&
            application.Status != "OnHold")
        {
            return Conflict(new
            {
                message = "This application has already been reviewed."
            });
        }

        application.Status = "Rejected";
        application.ReviewedAt = DateTime.UtcNow;
        application.ReviewNotes = request.ReviewNotes?.Trim();
        application.ReviewedByUserId = adminUserId;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Teacher application rejected successfully.",
            applicationId = application.ApplicationId,
            status = application.Status,
            reviewedByUserId = adminUserId
        });
    }
}
