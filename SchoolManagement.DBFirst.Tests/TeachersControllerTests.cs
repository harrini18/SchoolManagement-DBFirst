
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
    public class TeachersControllerTests
    {
        private readonly Mock<IPasswordHasher<User>> _passwordHasher;

        public TeachersControllerTests()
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

        private TeachersController CreateController(
            SchoolManagementContext context)
        {
            return new TeachersController(
                context,
                _passwordHasher.Object
            );
        }

        private static async Task SeedTeacher(
            SchoolManagementContext context)
        {
            var user = new User
            {
                UserId = 1,
                Name = "Ananya Kumar",
                Dob = new DateOnly(1990, 5, 15),
                Email = "ananya@test.com",
                PasswordHash = "EXISTING_HASH",
                Role = "Teacher",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            context.Users.Add(user);

            context.TeacherRecords.Add(new TeacherRecord
            {
                TeacherId = 1,
                UserId = 1,
                EmployeeNumber = "EMP001",
                Subject = "Mathematics"
            });

            await context.SaveChangesAsync();
        }

        [Fact]
        public async Task CreateTeacher_ValidRequestCreatesTeacher()
        {
            using var context = CreateContext();

            var controller = CreateController(context);

            var request = new CreateTeacherRequest
            {
                Name = "Arun Kumar",
                Dob = new DateOnly(1992, 6, 10),
                Email = "arun@test.com",
                Password = "School@12345",
                EmployeeNumber = "EMP100",
                Subject = "Science"
            };

            var result = await controller.CreateTeacher(request);

            var created = Assert.IsType<CreatedAtActionResult>(
                result.Result
            );

            var response = Assert.IsType<TeacherResponse>(
                created.Value
            );

            Assert.Equal("Arun Kumar", response.Name);
            Assert.Equal("arun@test.com", response.Email);
            Assert.Equal("EMP100", response.EmployeeNumber);
            Assert.Equal("Science", response.Subject);
            Assert.True(response.IsActive);

            var savedUser = await context.Users
                .FirstAsync(u => u.Email == "arun@test.com");

            Assert.Equal("Teacher", savedUser.Role);
            Assert.Equal(
                "TEST_HASHED_PASSWORD",
                savedUser.PasswordHash
            );

            Assert.Single(context.TeacherRecords);

            _passwordHasher.Verify(
                h => h.HashPassword(
                    It.IsAny<User>(),
                    "School@12345"),
                Times.Once
            );
        }

        [Fact]
        public async Task CreateTeacher_DuplicateEmailReturnsConflict()
        {
            using var context = CreateContext();
            await SeedTeacher(context);

            var controller = CreateController(context);

            var request = new CreateTeacherRequest
            {
                Name = "Another Teacher",
                Dob = new DateOnly(1991, 3, 12),
                Email = "ananya@test.com",
                Password = "School@12345",
                EmployeeNumber = "EMP200",
                Subject = "English"
            };

            var result = await controller.CreateTeacher(request);

            Assert.IsType<ConflictObjectResult>(result.Result);

            Assert.Single(context.Users);
            Assert.Single(context.TeacherRecords);
        }

        [Fact]
        public async Task CreateTeacher_DuplicateEmployeeNumberReturnsConflict()
        {
            using var context = CreateContext();
            await SeedTeacher(context);

            var controller = CreateController(context);

            var request = new CreateTeacherRequest
            {
                Name = "Another Teacher",
                Dob = new DateOnly(1991, 3, 12),
                Email = "another@test.com",
                Password = "School@12345",
                EmployeeNumber = "EMP001",
                Subject = "English"
            };

            var result = await controller.CreateTeacher(request);

            Assert.IsType<ConflictObjectResult>(result.Result);

            Assert.Single(context.Users);
            Assert.Single(context.TeacherRecords);
        }

        [Fact]
        public async Task CreateTeacher_FutureDateOfBirthReturnsBadRequest()
        {
            using var context = CreateContext();

            var controller = CreateController(context);

            var request = new CreateTeacherRequest
            {
                Name = "Future Teacher",
                Dob = DateOnly.FromDateTime(
                    DateTime.UtcNow.AddDays(10)),
                Email = "future@test.com",
                Password = "School@12345",
                EmployeeNumber = "EMP300",
                Subject = "Science"
            };

            var result = await controller.CreateTeacher(request);

            Assert.IsType<BadRequestObjectResult>(result.Result);

            Assert.Empty(context.Users);
            Assert.Empty(context.TeacherRecords);
        }

        [Fact]
        public async Task GetTeacherById_ExistingTeacherReturnsTeacher()
        {
            using var context = CreateContext();
            await SeedTeacher(context);

            var controller = CreateController(context);

            var result = await controller.GetTeacherById(1);

            var ok = Assert.IsType<OkObjectResult>(result.Result);

            var response = Assert.IsType<TeacherResponse>(ok.Value);

            Assert.Equal(1, response.TeacherId);
            Assert.Equal("Ananya Kumar", response.Name);
            Assert.Equal("ananya@test.com", response.Email);
            Assert.Equal("EMP001", response.EmployeeNumber);
            Assert.Equal("Mathematics", response.Subject);
        }

        [Fact]
        public async Task GetTeacherById_NonExistingTeacherReturnsNotFound()
        {
            using var context = CreateContext();

            var controller = CreateController(context);

            var result = await controller.GetTeacherById(999);

            Assert.IsType<NotFoundObjectResult>(result.Result);
        }

        [Fact]
        public async Task UpdateTeacher_ValidRequestUpdatesTeacher()
        {
            using var context = CreateContext();
            await SeedTeacher(context);

            var controller = CreateController(context);

            var request = new UpdateTeacherRequest
            {
                Name = "Ananya Raj",
                Dob = new DateOnly(1990, 5, 15),
                Email = "ananya.updated@test.com",
                EmployeeNumber = "EMP101",
                Subject = "Physics"
            };

            var result = await controller.UpdateTeacher(1, request);

            Assert.IsType<NoContentResult>(result);

            var savedUser = await context.Users
                .FirstAsync(u => u.UserId == 1);

            var savedTeacher = await context.TeacherRecords
                .FirstAsync(t => t.TeacherId == 1);

            Assert.Equal("Ananya Raj", savedUser.Name);
            Assert.Equal("ananya.updated@test.com", savedUser.Email);
            Assert.Equal("EMP101", savedTeacher.EmployeeNumber);
            Assert.Equal("Physics", savedTeacher.Subject);
        }

        [Fact]
        public async Task UpdateTeacher_DuplicateEmployeeNumberReturnsConflict()
        {
            using var context = CreateContext();
            await SeedTeacher(context);

            var secondUser = new User
            {
                UserId = 2,
                Name = "Meera",
                Dob = new DateOnly(1991, 4, 20),
                Email = "meera@test.com",
                PasswordHash = "EXISTING_HASH",
                Role = "Teacher",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            context.Users.Add(secondUser);

            context.TeacherRecords.Add(new TeacherRecord
            {
                TeacherId = 2,
                UserId = 2,
                EmployeeNumber = "EMP002",
                Subject = "English"
            });

            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var request = new UpdateTeacherRequest
            {
                Name = "Meera",
                Dob = new DateOnly(1991, 4, 20),
                Email = "meera@test.com",
                EmployeeNumber = "EMP001",
                Subject = "English"
            };

            var result = await controller.UpdateTeacher(2, request);

            Assert.IsType<ConflictObjectResult>(result);
        }

        [Fact]
        public async Task DeactivateTeacher_SoftDeletePreservesTeacherRecord()
        {
            using var context = CreateContext();
            await SeedTeacher(context);

            var controller = CreateController(context);

            var result = await controller.DeactivateTeacher(1);

            Assert.IsType<OkObjectResult>(result);

            var savedUser = await context.Users
                .FirstAsync(u => u.UserId == 1);

            var savedTeacher = await context.TeacherRecords
                .FirstAsync(t => t.TeacherId == 1);

            Assert.False(savedUser.IsActive);
            Assert.NotNull(savedTeacher);
        }

        [Fact]
        public async Task DeactivateTeacher_AlreadyInactiveTeacherReturnsNotFound()
        {
            using var context = CreateContext();
            await SeedTeacher(context);

            var user = await context.Users
                .FirstAsync(u => u.UserId == 1);

            user.IsActive = false;
            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var result = await controller.DeactivateTeacher(1);

            Assert.IsType<NotFoundObjectResult>(result);
        }
    }
}
