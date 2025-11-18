using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using SafeVault.Server.Controllers;
using SafeVault.Server.Infrastructure;
using SafeVault.Shared.DTOs;
using SafeVault.Shared.Models;

namespace SafeVault.Server.Tests;

public class LoginControllerTests
{
    private readonly Mock<ApplicationDbContext> _mockDbContext;
    private readonly Mock<IPasswordHasher<User>> _mockPasswordHasher;
    private readonly Mock<IConfiguration> _mockConfiguration;

    public LoginControllerTests()
    {
        _mockDbContext = new Mock<ApplicationDbContext>();
        _mockPasswordHasher = new Mock<IPasswordHasher<User>>();
        _mockConfiguration = new Mock<IConfiguration>();

        // Setup configuration mocks needed for token generation
        _mockConfiguration.Setup(c => c["Api:Key"]).Returns("ThisIsASuperSecretKeyThatShouldNotFallIntoTheHandsOfHackers12345678");
        _mockConfiguration.Setup(c => c["Api:Issuer"]).Returns("DefaultIssuer");
    }

    // Helper method to setup a mock DbSet
    private Mock<DbSet<T>> GetMockDbSet<T>(IQueryable<T> data) where T : class
    {
        var mockSet = new Mock<DbSet<T>>();
        mockSet.As<IQueryable<T>>().Setup(m => m.Provider).Returns(data.Provider);
        mockSet.As<IQueryable<T>>().Setup(m => m.Expression).Returns(data.Expression);
        mockSet.As<IQueryable<T>>().Setup(m => m.ElementType).Returns(data.ElementType);
        mockSet.As<IQueryable<T>>().Setup(m => m.GetEnumerator()).Returns(data.GetEnumerator());
        return mockSet;
    }

    // Test Case 1: Successful Login
    [Fact]
    public void Login_WithValidCredentials_ReturnsOkResultWithToken()
    {
        // ARRANGE
        var validEmail = "validuser@example.com";
        var loginDto = new UserLoginDto { Email = validEmail, Password = "CorrectPassword123" };
        var existingUser = new User 
        { 
            Id = 1, 
            Email = validEmail, 
            Password = "hashed_from_db", 
            FirstName = "Valid", 
            LastName = "User",
            Role = new Role { Id = 1, Type = "User" } 
        };

        var testUsers = new List<User> { existingUser }.AsQueryable();
        _mockDbContext.Setup(c => c.Users).Returns(GetMockDbSet(testUsers).Object);
        // Must mock the Include operation for Entity Framework
        _mockDbContext.Setup(m => m.Users.Include(It.IsAny<string>())).Returns(_mockDbContext.Object.Users);


        // Setup PasswordHasher to return Success for the correct password
        _mockPasswordHasher
            .Setup(h => h.VerifyHashedPassword(It.IsAny<User>(), "hashed_from_db", "CorrectPassword123"))
            .Returns(PasswordVerificationResult.Success);

        var controller = new LoginController(_mockConfiguration.Object, _mockDbContext.Object, _mockPasswordHasher.Object);

        // ACT
        var result = controller.Login(loginDto);

        // ASSERT
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        
        // Verify the response body contains a "token" property
        var value = okResult.Value as dynamic;
        ((string)value.token).Should().NotBeNullOrEmpty();
    }

    // Test Case 2: User Not Found
    [Fact]
    public void Login_WhenUserNotFound_ReturnsUnauthorizedResult()
    {
        // ARRANGE
        var loginDto = new UserLoginDto { Email = "nonexistent@example.com", Password = "anypassword" };
        
        // Setup an empty user list
        var testUsers = new List<User>().AsQueryable();
        _mockDbContext.Setup(c => c.Users).Returns(GetMockDbSet(testUsers).Object);
        _mockDbContext.Setup(m => m.Users.Include(It.IsAny<string>())).Returns(_mockDbContext.Object.Users);

        var controller = new LoginController(_mockConfiguration.Object, _mockDbContext.Object, _mockPasswordHasher.Object);

        // ACT
        var result = controller.Login(loginDto);

        // ASSERT
        result.Should().BeOfType<UnauthorizedResult>();
    }

    // Test Case 3: Incorrect Password
    [Fact]
    public void Login_WithIncorrectPassword_ReturnsUnauthorizedResult()
    {
        // ARRANGE
        var existingEmail = "user@example.com";
        var loginDto = new UserLoginDto { Email = existingEmail, Password = "WrongPassword" };
        var existingUser = new User 
        { 
            Id = 1, 
            Email = existingEmail, 
            Password = "correct_hashed_password"
        };

        var testUsers = new List<User> { existingUser }.AsQueryable();
        _mockDbContext.Setup(c => c.Users).Returns(GetMockDbSet(testUsers).Object);
        _mockDbContext.Setup(m => m.Users.Include(It.IsAny<string>())).Returns(_mockDbContext.Object.Users);

        // Setup PasswordHasher to return Failure for the wrong password
        _mockPasswordHasher
            .Setup(h => h.VerifyHashedPassword(It.IsAny<User>(), "correct_hashed_password", "WrongPassword"))
            .Returns(PasswordVerificationResult.Failed);

        var controller = new LoginController(_mockConfiguration.Object, _mockDbContext.Object, _mockPasswordHasher.Object);

        // ACT
        var result = controller.Login(loginDto);

        // ASSERT
        result.Should().BeOfType<UnauthorizedResult>();
    }
}