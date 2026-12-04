
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.DBFirst.API.Data;
using SchoolManagement.DBFirst.API.DTOs;
using SchoolManagement.DBFirst.API.Models;

namespace SchoolManagement.DBFirst.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TeacherApplicationsController : ControllerBase
{
    private readonly SchoolManagementContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;

    public TeacherApplicationsController(
        SchoolManagementContext context,
        IPasswordHasher<User> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    // POST: api/TeacherApplications
    // Public endpoint for submitting teacher applications.
    [HttpPost]
    public async Task<ActionResult<TeacherApplicationResponse>>
        SubmitApplication(CreateTeacherApplicationRequest request)
    {
        // 1. Validate date of birth.
        if (request.Dob == default ||
            request.Dob > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            return BadRequest(new
            {
                message = "Please provide a valid date of birth."
            });
        }

        // 2. Normalize user input.
        string name = request.Name.Trim();
        string email = request.Email.Trim().ToLowerInvariant();
        string employeeNumber = request.EmployeeNumber.Trim();
        string subject = request.Subject.Trim();

        // 3. Check whether this email already belongs to an account.
        bool accountExists = await _context.Users
            .AnyAsync(u => u.Email.ToLower() == email);

        if (accountExists)
        {
            return Conflict(new
            {
                message = "An account with this email already exists."
            });
        }

        // 4. Check for an existing Pending or OnHold application.
        bool existingEmailApplication =
            await _context.TeacherApplications.AnyAsync(a =>
                a.Email.ToLower() == email &&
                (a.Status == "Pending" || a.Status == "OnHold"));

        if (existingEmailApplication)
        {
            return Conflict(new
            {
                message = "An active application already exists for this email."
            });
        }

        // 5. Check whether the employee number is already assigned.
        // Comparison is case-insensitive.
        bool employeeNumberExists = await _context.TeacherRecords
            .AnyAsync(t =>
                t.EmployeeNumber.ToLower() == employeeNumber.ToLower());

        if (employeeNumberExists)
        {
            return Conflict(new
            {
                message = "This employee number is already registered."
            });
        }

        // 6. Check for another Pending or OnHold application
        // using the same employee number.
        // Comparison is case-insensitive.
        bool existingEmployeeApplication =
            await _context.TeacherApplications.AnyAsync(a =>
                a.EmployeeNumber.ToLower() == employeeNumber.ToLower() &&
                (a.Status == "Pending" || a.Status == "OnHold"));

        if (existingEmployeeApplication)
        {
            return Conflict(new
            {
                message = "An application with this employee number already exists."
            });
        }

        // 7. Hash the password before storing it.
        var passwordOwner = new User
        {
            Email = email
        };

        string passwordHash = _passwordHasher.HashPassword(
            passwordOwner,
            request.Password
        );

        // 8. Create a pending application.
        var application = new TeacherApplication
        {
            Name = name,
            Dob = request.Dob,
            Email = email,
            PasswordHash = passwordHash,
            EmployeeNumber = employeeNumber,
            Subject = subject,
            Status = "Pending"
        };

        _context.TeacherApplications.Add(application);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                message = "The application could not be submitted. The email or employee number may already be in use."
            });
        }

        // 9. Prepare a safe response.
        var response = new TeacherApplicationResponse
        {
            ApplicationId = application.ApplicationId,
            Name = application.Name,
            Dob = application.Dob,
            Email = application.Email,
            EmployeeNumber = application.EmployeeNumber,
            Subject = application.Subject,
            Status = application.Status,
            SubmittedAt = application.SubmittedAt
        };

        return StatusCode(
            StatusCodes.Status201Created,
            response
        );
    }
}
