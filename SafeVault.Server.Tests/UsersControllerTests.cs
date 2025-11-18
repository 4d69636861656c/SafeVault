using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using SafeVault.Server.Controllers;
using SafeVault.Server.Infrastructure;
using SafeVault.Shared.DTOs;
using SafeVault.Shared.Models;

namespace SafeVault.Server.Tests;

public class UsersControllerTests
{
    // Mock dependencies needed by the UsersController
    private readonly Mock<ApplicationDbContext> _mockDbContext;
    private readonly Mock<IPasswordHasher<User>> _mockPasswordHasher;
    private readonly Mock<IDataProtectionProvider> _mockDataProtectionProvider;
    private readonly Mock<IDataProtector> _mockDataProtector;

    public UsersControllerTests()
    {
        _mockDbContext = new Mock<ApplicationDbContext>();
        _mockPasswordHasher = new Mock<IPasswordHasher<User>>();
        _mockDataProtectionProvider = new Mock<IDataProtectionProvider>();
        _mockDataProtector = new Mock<IDataProtector>();

        // Setup 1: When CreateProtector is called on the Provider, return our specific Protector mock
        // This happens when the UsersController constructor is executed
        _mockDataProtectionProvider
            .Setup(p => p.CreateProtector(It.IsAny<string>()))
            .Returns(_mockDataProtector.Object);

        // Setup 2: MOCK THE UNDERLYING BYTE[] METHOD
        // When Unprotect (the internal byte[] version) is called on our Protector mock, 
        // return a sample string converted back to bytes.
        _mockDataProtector
            .Setup(p => p.Unprotect(It.IsAny<byte[]>()))
            // We need to return bytes because the underlying method expects bytes
            .Returns(Encoding.UTF8.GetBytes("Decrypted Address Sample"));

        // Note: The rest of the setup for DbContext is in the individual test methods (GetAll_WhenUsersExist_ReturnsOkResultWithUsers)
    }

    // Test Case 1: Database has users
    [Fact]
    public void GetAll_WhenUsersExist_ReturnsOkResultWithUsers()
    {
        // ARRANGE
        var testUsers = new List<User>
        {
            new User { Id = 1, Email = "test1@example.com", FirstName = "Test1", LastName = "User1", Password = "hashedpassword1", Address = "Encrypted Address 1" },
            new User { Id = 2, Email = "test2@example.com", FirstName = "Test2", LastName = "User2", Password = "hashedpassword2", Address = "Encrypted Address 2" }
        }.AsQueryable();

        // Create a mock DbSet
        var mockSet = new Mock<DbSet<User>>();
        mockSet.As<IQueryable<User>>().Setup(m => m.Provider).Returns(testUsers.Provider);
        mockSet.As<IQueryable<User>>().Setup(m => m.Expression).Returns(testUsers.Expression);
        mockSet.As<IQueryable<User>>().Setup(m => m.ElementType).Returns(testUsers.ElementType);
        mockSet.As<IQueryable<User>>().Setup(m => m.GetEnumerator()).Returns(testUsers.GetEnumerator());

        // Tell the DbContext mock to return the mock DbSet when Users is accessed
        _mockDbContext.Setup(c => c.Users).Returns(mockSet.Object);

        var controller = new UsersController(
                _mockDbContext.Object,
                _mockPasswordHasher.Object,
                _mockDataProtectionProvider.Object
            );

        // ACT
        var result = controller.GetAll();

        // ASSERT
        // 1. Verify the result is an OK (HTTP 200) result
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;

        // 2. Verify the returned value is a List of UserDto
        okResult.Value.Should().BeAssignableTo<IEnumerable<UserDto>>();
        var usersList = okResult.Value as List<UserDto>;

        // 3. Verify the count and properties
        usersList.Should().HaveCount(2);
        usersList.First().Email.Should().Be("test1@example.com");
        // The password should be masked ("********") as defined in the controller
        usersList.First().Password.Should().Be("********");
        usersList.First().Address.Should().Be("Decrypted Address"); // Should be the mocked decrypted value
    }

    // Test Case 2: Database is empty
    [Fact]
    public void GetAll_WhenNoUsersExist_ReturnsNotFoundResult()
    {
        // ARRANGE
        // Setup a mock DbSet that is empty
        var testUsers = new List<User>().AsQueryable();
        var mockSet = new Mock<DbSet<User>>();
        mockSet.As<IQueryable<User>>().Setup(m => m.Provider).Returns(testUsers.Provider);
        // ... (setup other IQueryable members similarly as above) ...

        _mockDbContext.Setup(c => c.Users).Returns(mockSet.Object);

        var controller = new UsersController(
            _mockDbContext.Object,
            _mockPasswordHasher.Object,
            _mockDataProtectionProvider.Object
        );

        // ACT
        var result = controller.GetAll();

        // ASSERT
        // Verify the result is a NotFound (HTTP 404) result
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public void GetUser_WithValidId_ReturnsOkResultWithUserDto()
    {
        // ARRANGE
        int validUserId = 1;
        var testUsers = new List<User>
            {
                new User { Id = validUserId, Email = "test1@example.com", FirstName = "Test1", LastName = "User1", Password = "hashedpassword1", Address = "Encrypted Address 1" },
                new User { Id = 2, Email = "test2@example.com", FirstName = "Test2", LastName = "User2", Password = "hashedpassword2", Address = "Encrypted Address 2" }
            }.AsQueryable();

        // Setup the mock DbSet to return the test data
        var mockSet = new Mock<DbSet<User>>();
        mockSet.As<IQueryable<User>>().Setup(m => m.Provider).Returns(testUsers.Provider);
        mockSet.As<IQueryable<User>>().Setup(m => m.Expression).Returns(testUsers.Expression);
        mockSet.As<IQueryable<User>>().Setup(m => m.ElementType).Returns(testUsers.ElementType);
        mockSet.As<IQueryable<User>>().Setup(m => m.GetEnumerator()).Returns(testUsers.GetEnumerator());

        _mockDbContext.Setup(c => c.Users).Returns(mockSet.Object);

        var controller = new UsersController(
            _mockDbContext.Object,
            _mockPasswordHasher.Object,
            _mockDataProtectionProvider.Object // Ensure all dependencies are mocked
        );

        // ACT
        var result = controller.GetUser(validUserId);

        // ASSERT
        // Verify the result is an OK (HTTP 200) result
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;

        // Verify the returned value is a single UserDto
        okResult.Value.Should().BeOfType<UserDto>();
        var userDto = okResult.Value as UserDto;

        // Verify the user details are correct
        userDto.Id.Should().Be(validUserId);
        userDto.Email.Should().Be("test1@example.com");
        // The password should be masked ("********") as defined in the controller
        userDto.Password.Should().Be("********");
    }

    // Test Case 4: GetUser endpoint with an invalid ID
    [Fact]
    public void GetUser_WithInvalidId_ReturnsNotFoundResult()
    {
        // ARRANGE
        int invalidUserId = 999;
        var testUsers = new List<User>
            {
                new User { Id = 1, Email = "test1@example.com", Password = "test" }
            }.AsQueryable();

        // Setup the mock DbSet to return the test data
        var mockSet = new Mock<DbSet<User>>();
        mockSet.As<IQueryable<User>>().Setup(m => m.Provider).Returns(testUsers.Provider);
        mockSet.As<IQueryable<User>>().Setup(m => m.Expression).Returns(testUsers.Expression);
        mockSet.As<IQueryable<User>>().Setup(m => m.ElementType).Returns(testUsers.ElementType);
        mockSet.As<IQueryable<User>>().Setup(m => m.GetEnumerator()).Returns(testUsers.GetEnumerator());

        _mockDbContext.Setup(c => c.Users).Returns(mockSet.Object);

        var controller = new UsersController(
            _mockDbContext.Object,
            _mockPasswordHasher.Object,
            _mockDataProtectionProvider.Object
        );

        // ACT
        var result = controller.GetUser(invalidUserId);

        // ASSERT
        // Verify the result is a NotFound (HTTP 404) result
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public void AddUser_WhenValidData_ReturnsOkResultWithUserDto()
    {
        // ARRANGE
        var userDtoToAdd = new UserRegisterDto("newuser@example.com", "ValidPassword123", "New", "User", "123 Test St");

        // Setup the Users DbSet to be empty initially (no existing users)
        var mockUsersSet = new Mock<DbSet<User>>();
        _mockDbContext.Setup(c => c.Users).Returns(mockUsersSet.Object);

        // Setup the Data Protector mock for the Protect method (for the Address PII)
        _mockDataProtector.Setup(p => p.Protect(It.IsAny<string>())).Returns("MOCKED_ENCRYPTED_ADDRESS");


        var controller = new UsersController(
            _mockDbContext.Object,
            _mockPasswordHasher.Object,
            _mockDataProtectionProvider.Object
        );

        // ACT
        var result = controller.AddUser(userDtoToAdd);

        // ASSERT
        // 1. Verify the result is an OK (HTTP 200) result
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;

        // 2. Verify the returned value is a UserDto
        okResult.Value.Should().BeOfType<UserDto>();
        var returnedDto = okResult.Value as UserDto;

        // 3. Verify the details
        returnedDto.Email.Should().Be(userDtoToAdd.Email);
        // Verify that we return the masked password ("********") or the original plaintext address in the DTO
        returnedDto.Password.Should().Be("MOCKED_HASHED_PASSWORD_STRING"); // Based on your current controller return
        returnedDto.Address.Should().Be(userDtoToAdd.Address); // Your DTO returns the original address plaintext

        // 4. Verify that the DbContext methods were called (Add and SaveChanges)
        mockUsersSet.Verify(m => m.Add(It.IsAny<User>()), Times.Once);
        _mockDbContext.Verify(m => m.SaveChanges(), Times.Once);
    }

    // Test Case 6: Add a user with incomplete data (BadRequest)
    [Fact]
    public void AddUser_WhenIncompleteData_ReturnsBadRequest()
    {
        // ARRANGE
        var userDtoToAdd = new UserRegisterDto("missingpassword@example.com", null, "New Name", "", "");

        var controller = new UsersController(
            _mockDbContext.Object,
            _mockPasswordHasher.Object,
            _mockDataProtectionProvider.Object
        );

        // ACT
        var result = controller.AddUser(userDtoToAdd);

        // ASSERT
        result.Should().BeOfType<BadRequestObjectResult>();
        (result as BadRequestObjectResult).Value.Should().Be("Email and Password are required.");
    }

    // Test Case 7: Add a user with an email that already exists (Conflict)
    [Fact]
    public void AddUser_WhenEmailExists_ReturnsConflictResult()
    {
        // ARRANGE
        var existingEmail = "exists@example.com";
        var userDtoToAdd = new UserRegisterDto(existingEmail, "ValidPassword123", "", "", "");

        // Setup the Users DbSet to contain an existing user
        var testUsers = new List<User>
            {
                new User { Id = 1, Email = existingEmail, FirstName = "Test1", Password = "test" }
            }.AsQueryable();

        var mockUsersSet = new Mock<DbSet<User>>();
        mockUsersSet.As<IQueryable<User>>().Setup(m => m.Provider).Returns(testUsers.Provider);
        mockUsersSet.As<IQueryable<User>>().Setup(m => m.GetEnumerator()).Returns(testUsers.GetEnumerator());
        // ... (setup other IQueryable members) ...

        _mockDbContext.Setup(c => c.Users).Returns(mockUsersSet.Object);

        var controller = new UsersController(
            _mockDbContext.Object,
            _mockPasswordHasher.Object,
            _mockDataProtectionProvider.Object
        );

        // ACT
        var result = controller.AddUser(userDtoToAdd);

        // ASSERT
        result.Should().BeOfType<ConflictObjectResult>();
        (result as ConflictObjectResult).Value.Should().Be("A user with this email already exists.");

        // Verify that SaveChanges was NEVER called
        _mockDbContext.Verify(m => m.SaveChanges(), Times.Never);
    }
}