
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using SchoolManagement.DBFirst.API.Controllers;
using SchoolManagement.DBFirst.API.Data;
using SchoolManagement.DBFirst.API.DTOs;
using SchoolManagement.DBFirst.API.Models;
using Xunit;

namespace SchoolManagement.DBFirst.Tests
{
    public class TeacherApplicationsControllerTests
    {
        private readonly Mock<IPasswordHasher<User>> _passwordHasher;

        public TeacherApplicationsControllerTests()
        {
            _passwordHasher = new Mock<IPasswordHasher<User>>();

            _passwordHasher
                .Setup(h => h.HashPassword(
                    It.IsAny<User>(),
                    It.IsAny<string>()))
                .Returns("TEST_HASHED_PASSWORD");
        }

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

        private TeacherApplicationsController CreateController(
            SchoolManagementContext context)
        {
            return new TeacherApplicationsController(
                context,
                _passwordHasher.Object
            );
        }

        private static CreateTeacherApplicationRequest CreateRequest()
        {
            return new CreateTeacherApplicationRequest
            {
                Name = "Ananya Kumar",
                Dob = new DateOnly(1995, 5, 15),
                Email = "ananya@test.com",
                Password = "Teacher@12345",
                EmployeeNumber = "EMP100",
                Subject = "English"
            };
        }

        [Fact]
        public async Task SubmitApplication_ValidRequestCreatesPendingApplication()
        {
            using var context = CreateContext();

            var controller = CreateController(context);
            var request = CreateRequest();

            var result = await controller.SubmitApplication(request);

            var created = Assert.IsType<ObjectResult>(result.Result);

            Assert.Equal(201, created.StatusCode);

            var response = Assert.IsType<TeacherApplicationResponse>(
                created.Value
            );

            Assert.Equal("Ananya Kumar", response.Name);
            Assert.Equal("ananya@test.com", response.Email);
            Assert.Equal("EMP100", response.EmployeeNumber);
            Assert.Equal("English", response.Subject);
            Assert.Equal("Pending", response.Status);

            var savedApplication = await context.TeacherApplications
                .FirstAsync();

            Assert.Equal("Pending", savedApplication.Status);
            Assert.Equal("ananya@test.com", savedApplication.Email);
        }

        [Fact]
        public async Task SubmitApplication_PasswordIsHashedBeforeSaving()
        {
            using var context = CreateContext();

            var controller = CreateController(context);
            var request = CreateRequest();

            await controller.SubmitApplication(request);

            var savedApplication = await context.TeacherApplications
                .FirstAsync();

            Assert.Equal(
                "TEST_HASHED_PASSWORD",
                savedApplication.PasswordHash
            );

            _passwordHasher.Verify(
                h => h.HashPassword(
                    It.IsAny<User>(),
                    "Teacher@12345"),
                Times.Once
            );
        }

        [Fact]
        public async Task SubmitApplication_FutureDateOfBirthReturnsBadRequest()
        {
            using var context = CreateContext();

            var controller = CreateController(context);
            var request = CreateRequest();

            request.Dob = DateOnly.FromDateTime(
                DateTime.UtcNow.AddDays(10)
            );

            var result = await controller.SubmitApplication(request);

            Assert.IsType<BadRequestObjectResult>(result.Result);
            Assert.Empty(context.TeacherApplications);
        }

        [Fact]
        public async Task SubmitApplication_ExistingUserEmailReturnsConflict()
        {
            using var context = CreateContext();

            context.Users.Add(new User
            {
                Name = "Existing Student",
                Dob = new DateOnly(2008, 4, 12),
                Email = "ananya@test.com",
                PasswordHash = "EXISTING_HASH",
                Role = "Student",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });

            await context.SaveChangesAsync();

            var controller = CreateController(context);
            var request = CreateRequest();

            var result = await controller.SubmitApplication(request);

            Assert.IsType<ConflictObjectResult>(result.Result);
            Assert.Empty(context.TeacherApplications);
        }

        [Fact]
        public async Task SubmitApplication_PendingApplicationWithSameEmailReturnsConflict()
        {
            using var context = CreateContext();

            context.TeacherApplications.Add(new TeacherApplication
            {
                Name = "Existing Applicant",
                Dob = new DateOnly(1994, 3, 10),
                Email = "ananya@test.com",
                PasswordHash = "EXISTING_HASH",
                EmployeeNumber = "EMP200",
                Subject = "Mathematics",
                Status = "Pending",
                SubmittedAt = DateTime.UtcNow
            });

            await context.SaveChangesAsync();

            var controller = CreateController(context);
            var request = CreateRequest();

            var result = await controller.SubmitApplication(request);

            Assert.IsType<ConflictObjectResult>(result.Result);
            Assert.Single(context.TeacherApplications);
        }
    }
}
