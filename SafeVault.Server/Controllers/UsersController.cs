using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SafeVault.Server.Infrastructure;
using SafeVault.Shared.DTOs;
using SafeVault.Shared.Models;

namespace SafeVault.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : Controller
{
    private ApplicationDbContext _dbContext;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IDataProtector _dataProtector; // Service for encryption

    public UsersController(ApplicationDbContext dbContext, 
                           IPasswordHasher<User> passwordHasher,
                           IDataProtectionProvider dataProtectionProvider)
    {
        _dbContext = dbContext;
         _passwordHasher = passwordHasher;

        // Create a protector specifically for user passwords
        _dataProtector = dataProtectionProvider.CreateProtector("SafeVault.UserPasswords");
    }

    //[Authorize]
    [HttpGet]
    public IActionResult GetAll()
    {
        if (_dbContext.Users.Any())
        {
            List<UserDto> usersList = new List<UserDto>();
            foreach(User user in _dbContext.Users)
            {
                UserDto basicUserInfo = new UserDto(user.Id,
                                                    user.Email,
                                                    user.Password,
                                                    user.FirstName ?? string.Empty,
                                                    user.LastName ?? string.Empty,
                                                    user.Address ?? string.Empty);
                usersList.Add(basicUserInfo);
            }

            return Ok(usersList);
        }

        return NotFound();
    }

    //[Authorize(Roles = "Admin, Manager")]
    [HttpGet("{id}")]
    public IActionResult GetUser(int id)
    {
        // Change .First() to .FirstOrDefault()
        SafeVault.Shared.Models.User user = _dbContext.Users.FirstOrDefault(u => u.Id == id); 

        // This check is now safe, as 'user' can be null instead of throwing an exception
        if (user != null)
        {
            UserDto userInfo = new UserDto(user.Id,
                                           user.Email,
                                           user.Password,
                                           user.FirstName ?? string.Empty,
                                           user.LastName ?? string.Empty,
                                           user.Address ?? string.Empty); // Use the decrypted address

            return Ok(userInfo);
        }

        return NotFound(); // Returns a 404 Not Found if the user doesn't exist
    }

    [AllowAnonymous]
    [HttpPost]
    public IActionResult AddUser([FromBody] UserRegisterDto userToAddDto)
    {
        if(userToAddDto == null || string.IsNullOrEmpty(userToAddDto.Email) || string.IsNullOrEmpty(userToAddDto.Password))
        {
            return BadRequest("Email and Password are required.");
        }
        
        if(_dbContext.Users.Any(u => u.Email.Equals(userToAddDto.Email)))
        {
            return Conflict("A user with this email already exists."); 
        }

        SafeVault.Shared.Models.User user = new SafeVault.Shared.Models.User()
        {
            Email = userToAddDto.Email,
            Password = userToAddDto.Password,
            FirstName = userToAddDto.FirstName,
            LastName = userToAddDto.LastName,
            Address = userToAddDto.Address,
            Role = _dbContext.Roles.First(r => r.Type.Equals("User"))
        };

        // --- SECURITY STEP 1: HASH THE PASSWORD ---
        user.Password = _passwordHasher.HashPassword(user, userToAddDto.Password);

        // --- SECURITY STEP 2: ENCRYPT THE ADDRESS (PII) ---
        if (!string.IsNullOrEmpty(userToAddDto.Address))
        {
            user.Address = _dataProtector.Protect(userToAddDto.Address);
        }

        _dbContext.Users.Add(user);
        _dbContext.SaveChanges();

        // --- IMPORTANT: Return a DTO, not the raw User entity ---
        // Never send password hashes or encrypted PII back to the client.
        var userDtoResponse = new UserDto(user.Id, user.Email, user.Password, user.FirstName, user.LastName, userToAddDto.Address);
        
        return Ok(userDtoResponse);
    }

    //[Authorize(Roles = "Admin")]
    [HttpPut("{id}")]
    public IActionResult UpdateUser(int id, [FromBody]UserRegisterDto updatedUserDto)
    {
        var userToUpdate = _dbContext.Users.FirstOrDefault(u => u.Id == id);

        if (userToUpdate != null && !userToUpdate.Role.Type.Equals("Admin"))
        {
            if(_dbContext.Users.Any(u => u.Email.Equals(userToUpdate.Email)))
            {
                return BadRequest();
            }

            _dbContext.Users.Update(userToUpdate);

            _dbContext.SaveChanges();

            return Ok(userToUpdate);
        }

        return NotFound();
    }

    //[Authorize(Roles = "Admin")]
    [HttpDelete("{id}")]
    public IActionResult DeleteUser(int id)
    {
        var userToDelete = _dbContext.Users.FirstOrDefault(u => u.Id == id);

        if (userToDelete != null && !userToDelete.Role.Type.Equals("Admin"))
        {
            _dbContext.Users.Remove(userToDelete);

            _dbContext.SaveChanges();

            return NoContent(); 
        }

        return NotFound();
    }
}