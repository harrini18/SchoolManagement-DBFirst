
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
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
    public class StudentsControllerTests
    {
        private readonly Mock<IPasswordHasher<User>> _passwordHasher;

        public StudentsControllerTests()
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

        private StudentsController CreateController(
            SchoolManagementContext context)
        {
            return new StudentsController(
                context,
                _passwordHasher.Object
            );
        }

        private static void SetUser(
            StudentsController controller,
            int userId,
            string role)
        {
            var claims = new[]
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    userId.ToString()
                ),
                new Claim(ClaimTypes.Role, role)
            };

            var identity = new ClaimsIdentity(claims, "Test");

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(identity)
                }
            };
        }

        private static async Task SeedStudent(
            SchoolManagementContext context)
        {
            var user = new User
            {
                UserId = 1,
                Name = "Kavya",
                Dob = new DateOnly(2008, 4, 12),
                Email = "kavya@test.com",
                PasswordHash = "EXISTING_HASH",
                Role = "Student",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            context.Users.Add(user);

            context.StudentRecords.Add(new StudentRecord
            {
                StudentId = 1,
                UserId = 1,
                AdmissionNumber = "ADM001",
                Class = "9-A"
            });

            await context.SaveChangesAsync();
        }

        [Fact]
        public async Task CreateStudent_ValidRequestCreatesStudent()
        {
            using var context = CreateContext();

            var controller = CreateController(context);

            var request = new CreateStudentRequest
            {
                Name = "Arun Kumar",
                Dob = new DateOnly(2008, 5, 15),
                Email = "arun@test.com",
                Password = "School@12345",
                AdmissionNumber = "ADM100",
                Class = "10-A"
            };

            var result = await controller.CreateStudent(request);

            var created = Assert.IsType<CreatedAtActionResult>(
                result.Result
            );

            var response = Assert.IsType<StudentResponse>(
                created.Value
            );

            Assert.Equal("Arun Kumar", response.Name);
            Assert.Equal("arun@test.com", response.Email);
            Assert.True(response.IsActive);

            var savedUser = await context.Users
                .FirstAsync(u => u.Email == "arun@test.com");

            Assert.Equal("Student", savedUser.Role);
            Assert.Equal(
                "TEST_HASHED_PASSWORD",
                savedUser.PasswordHash
            );

            Assert.Single(context.StudentRecords);

            _passwordHasher.Verify(
                h => h.HashPassword(
                    It.IsAny<User>(),
                    "School@12345"),
                Times.Once
            );
        }

        [Fact]
        public async Task CreateStudent_DuplicateEmailReturnsConflict()
        {
            using var context = CreateContext();
            await SeedStudent(context);

            var controller = CreateController(context);

            var request = new CreateStudentRequest
            {
                Name = "Another Student",
                Dob = new DateOnly(2008, 5, 15),
                Email = "kavya@test.com",
                Password = "School@12345",
                AdmissionNumber = "ADM200",
                Class = "10-A"
            };

            var result = await controller.CreateStudent(request);

            Assert.IsType<ConflictObjectResult>(result.Result);

            Assert.Single(context.Users);
            Assert.Single(context.StudentRecords);
        }

        [Fact]
        public async Task CreateStudent_FutureDateOfBirthReturnsBadRequest()
        {
            using var context = CreateContext();

            var controller = CreateController(context);

            var request = new CreateStudentRequest
            {
                Name = "Future Student",
                Dob = DateOnly.FromDateTime(
                    DateTime.UtcNow.AddDays(10)),
                Email = "future@test.com",
                Password = "School@12345",
                AdmissionNumber = "ADM300",
                Class = "10-A"
            };

            var result = await controller.CreateStudent(request);

            Assert.IsType<BadRequestObjectResult>(result.Result);

            Assert.Empty(context.Users);
        }

        [Fact]
        public async Task GetMyProfile_StudentCanViewOwnProfile()
        {
            using var context = CreateContext();
            await SeedStudent(context);

            var controller = CreateController(context);
            SetUser(controller, 1, "Student");

            var result = await controller.GetMyProfile();

            var ok = Assert.IsType<OkObjectResult>(result.Result);

            var response = Assert.IsType<StudentResponse>(ok.Value);

            Assert.Equal("Kavya", response.Name);
            Assert.Equal("kavya@test.com", response.Email);
            Assert.Equal(1, response.StudentId);
        }

        [Fact]
        public async Task DeactivateStudent_SoftDeletePreservesStudentRecord()
        {
            using var context = CreateContext();
            await SeedStudent(context);

            var controller = CreateController(context);

            var result = await controller.DeactivateStudent(1);

            Assert.IsType<OkObjectResult>(result);

            var savedUser = await context.Users
                .FirstAsync(u => u.UserId == 1);

            var savedStudent = await context.StudentRecords
                .FirstAsync(s => s.StudentId == 1);

            Assert.False(savedUser.IsActive);
            Assert.NotNull(savedStudent);
        }
    }
}
