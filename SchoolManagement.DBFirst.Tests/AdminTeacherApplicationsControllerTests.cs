
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SchoolManagement.DBFirst.API.Controllers;
using SchoolManagement.DBFirst.API.Data;
using SchoolManagement.DBFirst.API.DTOs;
using SchoolManagement.DBFirst.API.Models;
using Xunit;

namespace SchoolManagement.DBFirst.Tests
{
    public class AdminTeacherApplicationsControllerTests
    {
        private static SchoolManagementContext CreateContext()
        {
            var options =
                new DbContextOptionsBuilder<SchoolManagementContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .ConfigureWarnings(w =>
                        w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                    .Options;

            return new SchoolManagementContext(options);
        }

        private static AdminTeacherApplicationsController CreateController(
            SchoolManagementContext context,
            int adminUserId = 1)
        {
            var controller =
                new AdminTeacherApplicationsController(context);

            var claims = new[]
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    adminUserId.ToString()
                ),
                new Claim(ClaimTypes.Role, "Admin")
            };

            var identity = new ClaimsIdentity(claims, "Test");

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(identity)
                }
            };

            return controller;
        }

        private static async Task<TeacherApplication> SeedApplication(
            SchoolManagementContext context)
        {
            var application = new TeacherApplication
            {
                Name = "Ananya Kumar",
                Dob = new DateOnly(1995, 5, 15),
                Email = "ananya@test.com",
                PasswordHash = "TEST_HASHED_PASSWORD",
                EmployeeNumber = "EMP100",
                Subject = "English",
                Status = "Pending",
                SubmittedAt = DateTime.UtcNow
            };

            context.TeacherApplications.Add(application);
            await context.SaveChangesAsync();

            return application;
        }

        [Fact]
        public async Task GetPendingApplications_ReturnsPendingApplications()
        {
            using var context = CreateContext();

            await SeedApplication(context);

            context.TeacherApplications.Add(new TeacherApplication
            {
                Name = "Rejected Applicant",
                Dob = new DateOnly(1990, 2, 10),
                Email = "rejected@test.com",
                PasswordHash = "TEST_HASH",
                EmployeeNumber = "EMP200",
                Subject = "Science",
                Status = "Rejected",
                SubmittedAt = DateTime.UtcNow
            });

            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var result = await controller.GetPendingApplications();

            var ok = Assert.IsType<OkObjectResult>(result.Result);

            var applications =
                Assert.IsAssignableFrom<
                    IEnumerable<TeacherApplicationResponse>>(ok.Value);

            Assert.Single(applications);
            Assert.Equal("Pending", applications.First().Status);
        }

        [Fact]
        public async Task ApproveApplication_CreatesTeacherAccount()
        {
            using var context = CreateContext();

            var admin = new User
            {
                UserId = 1,
                Name = "School Admin",
                Dob = new DateOnly(1985, 1, 1),
                Email = "admin@test.com",
                PasswordHash = "ADMIN_HASH",
                Role = "Admin",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            context.Users.Add(admin);

            var application = await SeedApplication(context);

            var controller = CreateController(context);

            var request = new ReviewTeacherApplicationRequest
            {
                ReviewNotes = "Documents verified."
            };

            var result = await controller.ApproveApplication(
                application.ApplicationId,
                request
            );

            var ok = Assert.IsType<OkObjectResult>(result);

            var savedApplication = await context.TeacherApplications
                .FirstAsync();

            var teacher = await context.Users
                .FirstAsync(u => u.Email == "ananya@test.com");

            var teacherRecord = await context.TeacherRecords
                .FirstAsync();

            Assert.Equal("Approved", savedApplication.Status);
            Assert.Equal("Teacher", teacher.Role);
            Assert.True(teacher.IsActive);
            Assert.Equal("EMP100", teacherRecord.EmployeeNumber);
            Assert.Equal(1, savedApplication.ReviewedByUserId);
            Assert.Equal("Documents verified.", savedApplication.ReviewNotes);
            Assert.NotNull(savedApplication.ReviewedAt);
            Assert.NotNull(ok.Value);
        }

        [Fact]
        public async Task RejectApplication_ChangesStatusToRejected()
        {
            using var context = CreateContext();

            context.Users.Add(new User
            {
                UserId = 1,
                Name = "School Admin",
                Dob = new DateOnly(1985, 1, 1),
                Email = "admin@test.com",
                PasswordHash = "ADMIN_HASH",
                Role = "Admin",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });

            await context.SaveChangesAsync();

            var application = await SeedApplication(context);

            var controller = CreateController(context);

            var request = new ReviewTeacherApplicationRequest
            {
                ReviewNotes = "Incomplete documents."
            };

            var result = await controller.RejectApplication(
                application.ApplicationId,
                request
            );

            Assert.IsType<OkObjectResult>(result);

            var savedApplication = await context.TeacherApplications
                .FirstAsync();

            Assert.Equal("Rejected", savedApplication.Status);
            Assert.Equal(1, savedApplication.ReviewedByUserId);
            Assert.Equal(
                "Incomplete documents.",
                savedApplication.ReviewNotes
            );

            // The Admin account must remain.
            Assert.Single(context.Users);

            var remainingUser = await context.Users.FirstAsync();

            Assert.Equal("Admin", remainingUser.Role);

            // Rejection must not create a Teacher account.
            Assert.Empty(context.TeacherRecords);
        }

        [Fact]
        public async Task ApproveApplication_AlreadyReviewedApplicationReturnsConflict()
        {
            using var context = CreateContext();

            var application = await SeedApplication(context);

            application.Status = "Rejected";
            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var request = new ReviewTeacherApplicationRequest
            {
                ReviewNotes = "Trying to approve again."
            };

            var result = await controller.ApproveApplication(
                application.ApplicationId,
                request
            );

            Assert.IsType<ConflictObjectResult>(result);
            Assert.Empty(context.Users);
            Assert.Empty(context.TeacherRecords);
        }

        [Fact]
        public async Task GetApplicationById_UnknownIdReturnsNotFound()
        {
            using var context = CreateContext();

            var controller = CreateController(context);

            var result = await controller.GetApplicationById(999);

            Assert.IsType<NotFoundObjectResult>(result.Result);
        }

        // New test 1: Admin can place a Pending application on hold.
        [Fact]
        public async Task HoldApplication_PendingApplicationChangesToOnHold()
        {
            using var context = CreateContext();

            var application = await SeedApplication(context);
            var controller = CreateController(context);

            var request = new ReviewTeacherApplicationRequest
            {
                ReviewNotes = "Waiting for additional documents."
            };

            var result = await controller.HoldApplication(
                application.ApplicationId,
                request
            );

            Assert.IsType<OkObjectResult>(result);

            var savedApplication = await context.TeacherApplications
                .FirstAsync();

            Assert.Equal("OnHold", savedApplication.Status);
            Assert.Equal(1, savedApplication.ReviewedByUserId);
            Assert.Equal(
                "Waiting for additional documents.",
                savedApplication.ReviewNotes
            );
            Assert.NotNull(savedApplication.ReviewedAt);
        }

        // New test 2: Admin can resume an OnHold application.
        [Fact]
        public async Task ResumeApplication_OnHoldApplicationReturnsToPending()
        {
            using var context = CreateContext();

            var application = await SeedApplication(context);

            application.Status = "OnHold";
            application.ReviewedByUserId = 1;
            application.ReviewedAt = DateTime.UtcNow;
            application.ReviewNotes = "Waiting for documents.";

            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var result = await controller.ResumeApplication(
                application.ApplicationId
            );

            Assert.IsType<OkObjectResult>(result);

            var savedApplication = await context.TeacherApplications
                .FirstAsync();

            Assert.Equal("Pending", savedApplication.Status);
            Assert.Null(savedApplication.ReviewedByUserId);
            Assert.Null(savedApplication.ReviewedAt);
            Assert.Null(savedApplication.ReviewNotes);
        }

        // New test 3: A Pending application cannot be resumed.
        [Fact]
        public async Task ResumeApplication_PendingApplicationReturnsConflict()
        {
            using var context = CreateContext();

            var application = await SeedApplication(context);
            var controller = CreateController(context);

            var result = await controller.ResumeApplication(
                application.ApplicationId
            );

            Assert.IsType<ConflictObjectResult>(result);

            var savedApplication = await context.TeacherApplications
                .FirstAsync();

            Assert.Equal("Pending", savedApplication.Status);
        }

        // New test 4: An OnHold application cannot be put on hold again.
        [Fact]
        public async Task HoldApplication_AlreadyOnHoldApplicationReturnsConflict()
        {
            using var context = CreateContext();

            var application = await SeedApplication(context);

            application.Status = "OnHold";
            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var request = new ReviewTeacherApplicationRequest
            {
                ReviewNotes = "Trying to hold again."
            };

            var result = await controller.HoldApplication(
                application.ApplicationId,
                request
            );

            Assert.IsType<ConflictObjectResult>(result);

            var savedApplication = await context.TeacherApplications
                .FirstAsync();

            Assert.Equal("OnHold", savedApplication.Status);
        }

        // New test 5: Holding an unknown application returns NotFound.
        [Fact]
        public async Task HoldApplication_UnknownIdReturnsNotFound()
        {
            using var context = CreateContext();

            var controller = CreateController(context);

            var request = new ReviewTeacherApplicationRequest
            {
                ReviewNotes = "Test review."
            };

            var result = await controller.HoldApplication(999, request);

            Assert.IsType<NotFoundObjectResult>(result);
        }
    }
}
