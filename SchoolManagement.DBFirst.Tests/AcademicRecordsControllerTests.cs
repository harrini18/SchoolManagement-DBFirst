
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.DBFirst.API.Controllers;
using SchoolManagement.DBFirst.API.Data;
using SchoolManagement.DBFirst.API.DTOs;
using SchoolManagement.DBFirst.API.Models;
using Xunit;

namespace SchoolManagement.DBFirst.Tests
{
    public class AcademicRecordsControllerTests
    {
        private static SchoolManagementContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<SchoolManagementContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new SchoolManagementContext(options);
        }

        private static void SetUser(
            AcademicRecordsController controller,
            int userId,
            string role)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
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

        private static void SetUserWithoutId(
            AcademicRecordsController controller,
            string role)
        {
            var claims = new[]
            {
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

        private static async Task SeedData(SchoolManagementContext context)
        {
            context.Users.AddRange(
                new User
                {
                    UserId = 10,
                    Name = "Admin User",
                    Email = "admin@test.com",
                    PasswordHash = "test-hash",
                    Role = "Admin",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new User
                {
                    UserId = 11,
                    Name = "Ananya Kumar",
                    Email = "ananya@test.com",
                    PasswordHash = "test-hash",
                    Role = "Teacher",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new User
                {
                    UserId = 12,
                    Name = "Other Teacher",
                    Email = "other@test.com",
                    PasswordHash = "test-hash",
                    Role = "Teacher",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new User
                {
                    UserId = 13,
                    Name = "Kavya",
                    Email = "kavya@test.com",
                    PasswordHash = "test-hash",
                    Role = "Student",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new User
                {
                    UserId = 14,
                    Name = "Other Student",
                    Email = "otherstudent@test.com",
                    PasswordHash = "test-hash",
                    Role = "Student",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                }
            );

            context.StudentRecords.AddRange(
                new StudentRecord
                {
                    StudentId = 101,
                    UserId = 13,
                    AdmissionNumber = "TEST001",
                    Class = "10-A"
                },
                new StudentRecord
                {
                    StudentId = 102,
                    UserId = 14,
                    AdmissionNumber = "TEST002",
                    Class = "10-B"
                }
            );

            context.AcademicRecords.AddRange(
                new AcademicRecord
                {
                    RecordId = 201,
                    StudentId = 101,
                    Subject = "English",
                    AssessmentName = "Unit Test 1",
                    MarksObtained = 85,
                    MaximumMarks = 100,
                    AcademicYear = "2026-2027",
                    CreatedByUserId = 11,
                    CreatedAt = DateTime.UtcNow
                },
                new AcademicRecord
                {
                    RecordId = 202,
                    StudentId = 102,
                    Subject = "Mathematics",
                    AssessmentName = "Unit Test 1",
                    MarksObtained = 90,
                    MaximumMarks = 100,
                    AcademicYear = "2026-2027",
                    CreatedByUserId = 12,
                    CreatedAt = DateTime.UtcNow
                }
            );

            await context.SaveChangesAsync();
        }

        private static UpdateAcademicRecordRequest CreateUpdateRequest()
        {
            return new UpdateAcademicRecordRequest
            {
                Subject = "Science",
                AssessmentName = "Updated Test",
                MarksObtained = 95,
                MaximumMarks = 100,
                AcademicYear = "2026-2027",
                Remarks = "Updated performance"
            };
        }

        [Fact]
        public async Task GetAll_StudentOnlySeesTheirOwnRecords()
        {
            using var context = CreateContext();
            await SeedData(context);

            var controller = new AcademicRecordsController(context);
            SetUser(controller, 13, "Student");

            var result = await controller.GetAll();

            var okResult = Assert.IsType<OkObjectResult>(result);

            var records = Assert.IsAssignableFrom<
                IEnumerable<AcademicRecordResponse>>(okResult.Value);

            Assert.Single(records);
            Assert.Equal(101, records.First().StudentId);
        }

        [Fact]
        public async Task GetAll_TeacherOnlySeesRecordsTheyCreated()
        {
            using var context = CreateContext();
            await SeedData(context);

            var controller = new AcademicRecordsController(context);
            SetUser(controller, 11, "Teacher");

            var result = await controller.GetAll();

            var okResult = Assert.IsType<OkObjectResult>(result);

            var records = Assert.IsAssignableFrom<
                IEnumerable<AcademicRecordResponse>>(okResult.Value);

            Assert.Single(records);
            Assert.Equal("Ananya Kumar", records.First().CreatedByName);
        }

        [Fact]
        public async Task GetAll_AdminCanSeeAllRecords()
        {
            using var context = CreateContext();
            await SeedData(context);

            var controller = new AcademicRecordsController(context);
            SetUser(controller, 10, "Admin");

            var result = await controller.GetAll();

            var okResult = Assert.IsType<OkObjectResult>(result);

            var records = Assert.IsAssignableFrom<
                IEnumerable<AcademicRecordResponse>>(okResult.Value);

            Assert.Equal(2, records.Count());
        }

        [Fact]
        public async Task Create_ReturnsBadRequestWhenMarksExceedMaximum()
        {
            using var context = CreateContext();
            await SeedData(context);

            var controller = new AcademicRecordsController(context);
            SetUser(controller, 11, "Teacher");

            var request = new CreateAcademicRecordRequest
            {
                StudentId = 101,
                Subject = "Mathematics",
                AssessmentName = "Invalid Test",
                MarksObtained = 110,
                MaximumMarks = 100,
                AcademicYear = "2026-2027",
                Remarks = "Invalid marks test"
            };

            var result = await controller.Create(request);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Create_ReturnsCreatedWhenRequestIsValid()
        {
            using var context = CreateContext();
            await SeedData(context);

            var controller = new AcademicRecordsController(context);
            SetUser(controller, 11, "Teacher");

            var request = new CreateAcademicRecordRequest
            {
                StudentId = 101,
                Subject = "Science",
                AssessmentName = "Unit Test 2",
                MarksObtained = 95,
                MaximumMarks = 100,
                AcademicYear = "2026-2027",
                Remarks = "Good performance"
            };

            var result = await controller.Create(request);

            var createdResult = Assert.IsType<CreatedAtActionResult>(result);

            var response = Assert.IsType<AcademicRecordResponse>(
                createdResult.Value);

            Assert.Equal(101, response.StudentId);
            Assert.Equal(95, response.MarksObtained);

            Assert.Equal(11, context.AcademicRecords
                .Single(r => r.RecordId == response.RecordId)
                .CreatedByUserId);
        }

        [Fact]
        public async Task GetById_StudentCannotViewAnotherStudentsRecord()
        {
            using var context = CreateContext();
            await SeedData(context);

            var controller = new AcademicRecordsController(context);
            SetUser(controller, 13, "Student");

            var result = await controller.GetById(202);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task GetById_TeacherCannotViewAnotherTeachersRecord()
        {
            using var context = CreateContext();
            await SeedData(context);

            var controller = new AcademicRecordsController(context);
            SetUser(controller, 11, "Teacher");

            var result = await controller.GetById(202);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Update_TeacherCannotUpdateAnotherTeachersRecord()
        {
            using var context = CreateContext();
            await SeedData(context);

            var controller = new AcademicRecordsController(context);
            SetUser(controller, 11, "Teacher");

            var result = await controller.Update(
                202,
                CreateUpdateRequest());

            Assert.IsType<ForbidResult>(result);

            var savedRecord = await context.AcademicRecords
                .FirstAsync(r => r.RecordId == 202);

            Assert.Equal("Mathematics", savedRecord.Subject);
            Assert.Equal(90, savedRecord.MarksObtained);
        }

        [Fact]
        public async Task Delete_TeacherCannotDeleteAnotherTeachersRecord()
        {
            using var context = CreateContext();
            await SeedData(context);

            var controller = new AcademicRecordsController(context);
            SetUser(controller, 11, "Teacher");

            var result = await controller.Delete(202);

            Assert.IsType<ForbidResult>(result);

            Assert.NotNull(await context.AcademicRecords
                .FindAsync(202));
        }

        [Fact]
        public async Task Update_TeacherCanUpdateOwnRecord()
        {
            using var context = CreateContext();
            await SeedData(context);

            var controller = new AcademicRecordsController(context);
            SetUser(controller, 11, "Teacher");

            var result = await controller.Update(
                201,
                CreateUpdateRequest());

            var ok = Assert.IsType<OkObjectResult>(result);

            var response = Assert.IsType<AcademicRecordResponse>(ok.Value);

            Assert.Equal("Science", response.Subject);
            Assert.Equal(95, response.MarksObtained);

            var savedRecord = await context.AcademicRecords
                .FirstAsync(r => r.RecordId == 201);

            Assert.Equal("Science", savedRecord.Subject);
        }

        [Fact]
        public async Task Delete_TeacherCanDeleteOwnRecord()
        {
            using var context = CreateContext();
            await SeedData(context);

            var controller = new AcademicRecordsController(context);
            SetUser(controller, 11, "Teacher");

            var result = await controller.Delete(201);

            Assert.IsType<OkObjectResult>(result);

            Assert.Null(await context.AcademicRecords
                .FindAsync(201));
        }

        [Fact]
        public async Task Update_AdminCanUpdateAnyTeachersRecord()
        {
            using var context = CreateContext();
            await SeedData(context);

            var controller = new AcademicRecordsController(context);
            SetUser(controller, 10, "Admin");

            var result = await controller.Update(
                202,
                CreateUpdateRequest());

            var ok = Assert.IsType<OkObjectResult>(result);

            var response = Assert.IsType<AcademicRecordResponse>(ok.Value);

            Assert.Equal("Science", response.Subject);
            Assert.Equal(95, response.MarksObtained);
        }

        [Fact]
        public async Task Delete_AdminCanDeleteAnyTeachersRecord()
        {
            using var context = CreateContext();
            await SeedData(context);

            var controller = new AcademicRecordsController(context);
            SetUser(controller, 10, "Admin");

            var result = await controller.Delete(202);

            Assert.IsType<OkObjectResult>(result);

            Assert.Null(await context.AcademicRecords
                .FindAsync(202));
        }

        [Fact]
        public async Task GetAll_MissingUserIdClaimReturnsUnauthorized()
        {
            using var context = CreateContext();
            await SeedData(context);

            var controller = new AcademicRecordsController(context);
            SetUserWithoutId(controller, "Student");

            var result = await controller.GetAll();

            Assert.IsType<UnauthorizedResult>(result);
        }

        [Fact]
        public async Task Create_InvalidUserIdClaimReturnsUnauthorized()
        {
            using var context = CreateContext();
            await SeedData(context);

            var controller = new AcademicRecordsController(context);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "invalid"),
                new Claim(ClaimTypes.Role, "Teacher")
            };

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(
                        new ClaimsIdentity(claims, "Test"))
                }
            };

            var request = new CreateAcademicRecordRequest
            {
                StudentId = 101,
                Subject = "Science",
                AssessmentName = "Test",
                MarksObtained = 80,
                MaximumMarks = 100,
                AcademicYear = "2026-2027"
            };

            var result = await controller.Create(request);

            Assert.IsType<UnauthorizedResult>(result);
            Assert.Equal(2, context.AcademicRecords.Count());
        }

        [Fact]
        public async Task Update_InactiveStudentsRecordReturnsNotFound()
        {
            using var context = CreateContext();
            await SeedData(context);

            var student = await context.Users
                .FirstAsync(u => u.UserId == 13);

            student.IsActive = false;
            await context.SaveChangesAsync();

            var controller = new AcademicRecordsController(context);
            SetUser(controller, 10, "Admin");

            var result = await controller.Update(
                201,
                CreateUpdateRequest());

            Assert.IsType<NotFoundResult>(result);

            var savedRecord = await context.AcademicRecords
                .FirstAsync(r => r.RecordId == 201);

            Assert.Equal("English", savedRecord.Subject);
        }

        [Fact]
        public async Task Delete_InactiveStudentsRecordReturnsNotFound()
        {
            using var context = CreateContext();
            await SeedData(context);

            var student = await context.Users
                .FirstAsync(u => u.UserId == 13);

            student.IsActive = false;
            await context.SaveChangesAsync();

            var controller = new AcademicRecordsController(context);
            SetUser(controller, 10, "Admin");

            var result = await controller.Delete(201);

            Assert.IsType<NotFoundResult>(result);

            Assert.NotNull(await context.AcademicRecords
                .FindAsync(201));
        }
    }
}
