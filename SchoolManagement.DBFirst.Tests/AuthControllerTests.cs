
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using SchoolManagement.DBFirst.API.Controllers;
using SchoolManagement.DBFirst.API.Data;
using SchoolManagement.DBFirst.API.DTOs;
using SchoolManagement.DBFirst.API.Models;
using Xunit;

namespace SchoolManagement.DBFirst.Tests
{
    public class AuthControllerTests
    {
        private readonly Mock<IPasswordHasher<User>> _passwordHasher;

        private const string TestSecretKey =
            "ThisIsATestSecretKeyThatIsAtLeast32BytesLong!";

        public AuthControllerTests()
        {
            _passwordHasher = new Mock<IPasswordHasher<User>>();
        }

        private static SchoolManagementContext CreateContext()
        {
            var options =
                new DbContextOptionsBuilder<SchoolManagementContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .Options;

            return new SchoolManagementContext(options);
        }

        private AuthController CreateController(
            SchoolManagementContext context)
        {
            var settings = new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "SchoolManagement.API",
                ["Jwt:Audience"] = "SchoolManagement.React",
                ["Jwt:SecretKey"] = TestSecretKey,
                ["Jwt:ExpiryMinutes"] = "60"
            };

            IConfiguration configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(settings)
                .Build();

            return new AuthController(
                context,
                _passwordHasher.Object,
                configuration
            );
        }

        private static async Task SeedUser(
            SchoolManagementContext context,
            bool isActive = true)
        {
            context.Users.Add(new User
            {
                UserId = 1,
                Name = "Kavya",
                Dob = new DateOnly(2008, 4, 12),
                Email = "kavya@test.com",
                PasswordHash = "EXISTING_HASH",
                Role = "Student",
                IsActive = isActive,
                CreatedAt = DateTime.UtcNow
            });

            await context.SaveChangesAsync();
        }

        [Fact]
        public async Task Login_ValidCredentialsReturnsJwtToken()
        {
            using var context = CreateContext();
            await SeedUser(context);

            _passwordHasher
                .Setup(h => h.VerifyHashedPassword(
                    It.IsAny<User>(),
                    "EXISTING_HASH",
                    "School@12345"))
                .Returns(PasswordVerificationResult.Success);

            var controller = CreateController(context);

            var request = new LoginRequest
            {
                Email = "kavya@test.com",
                Password = "School@12345"
            };

            var result = await controller.Login(request);

            var ok = Assert.IsType<OkObjectResult>(result.Result);

            var response = Assert.IsType<LoginResponse>(ok.Value);

            Assert.False(string.IsNullOrWhiteSpace(response.Token));
            Assert.Equal(1, response.UserId);
            Assert.Equal("Kavya", response.Name);
            Assert.Equal("kavya@test.com", response.Email);
            Assert.Equal("Student", response.Role);
            Assert.True(response.ExpiresAt > DateTime.UtcNow);

            var handler = new JwtSecurityTokenHandler();
            var token = handler.ReadJwtToken(response.Token);

            Assert.Equal(
                "SchoolManagement.API",
                token.Issuer
            );

            Assert.Contains(
                "SchoolManagement.React",
                token.Audiences
            );

            Assert.Contains(
                token.Claims,
                c => c.Type == ClaimTypes.NameIdentifier &&
                     c.Value == "1"
            );

            Assert.Contains(
                token.Claims,
                c => c.Type == ClaimTypes.Role &&
                     c.Value == "Student"
            );

            _passwordHasher.Verify(
                h => h.VerifyHashedPassword(
                    It.IsAny<User>(),
                    "EXISTING_HASH",
                    "School@12345"),
                Times.Once
            );
        }

        [Fact]
        public async Task Login_InvalidPasswordReturnsUnauthorized()
        {
            using var context = CreateContext();
            await SeedUser(context);

            _passwordHasher
                .Setup(h => h.VerifyHashedPassword(
                    It.IsAny<User>(),
                    "EXISTING_HASH",
                    "WrongPassword"))
                .Returns(PasswordVerificationResult.Failed);

            var controller = CreateController(context);

            var request = new LoginRequest
            {
                Email = "kavya@test.com",
                Password = "WrongPassword"
            };

            var result = await controller.Login(request);

            Assert.IsType<UnauthorizedObjectResult>(result.Result);
        }

        [Fact]
        public async Task Login_UnknownEmailReturnsUnauthorized()
        {
            using var context = CreateContext();

            var controller = CreateController(context);

            var request = new LoginRequest
            {
                Email = "unknown@test.com",
                Password = "School@12345"
            };

            var result = await controller.Login(request);

            Assert.IsType<UnauthorizedObjectResult>(result.Result);

            _passwordHasher.Verify(
                h => h.VerifyHashedPassword(
                    It.IsAny<User>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()),
                Times.Never
            );
        }

        [Fact]
        public async Task Login_InactiveUserReturnsUnauthorized()
        {
            using var context = CreateContext();
            await SeedUser(context, isActive: false);

            var controller = CreateController(context);

            var request = new LoginRequest
            {
                Email = "kavya@test.com",
                Password = "School@12345"
            };

            var result = await controller.Login(request);

            Assert.IsType<UnauthorizedObjectResult>(result.Result);

            _passwordHasher.Verify(
                h => h.VerifyHashedPassword(
                    It.IsAny<User>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()),
                Times.Never
            );
        }

        [Fact]
        public async Task Login_EmailWithSpacesAndUppercaseIsNormalized()
        {
            using var context = CreateContext();
            await SeedUser(context);

            _passwordHasher
                .Setup(h => h.VerifyHashedPassword(
                    It.IsAny<User>(),
                    "EXISTING_HASH",
                    "School@12345"))
                .Returns(PasswordVerificationResult.Success);

            var controller = CreateController(context);

            var request = new LoginRequest
            {
                Email = "  KAVYA@TEST.COM  ",
                Password = "School@12345"
            };

            var result = await controller.Login(request);

            var ok = Assert.IsType<OkObjectResult>(result.Result);

            var response = Assert.IsType<LoginResponse>(ok.Value);

            Assert.Equal("kavya@test.com", response.Email);
            Assert.Equal(1, response.UserId);
        }
    }
}
