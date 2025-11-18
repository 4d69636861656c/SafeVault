using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SafeVault.Server.Infrastructure;
using SafeVault.Shared.Models;
using SafeVault.Shared.DTOs;
using Microsoft.AspNetCore.Identity;

namespace SafeVault.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LoginController : Controller
{
    private IConfiguration _configuration;
    private ApplicationDbContext _dbContext;
    private readonly IPasswordHasher<User> _passwordHasher;

    public LoginController(IConfiguration configuration, ApplicationDbContext dbContext, IPasswordHasher<User> passwordHasher)
    {
        _configuration = configuration;
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
    }

    [AllowAnonymous]
    [HttpPost]
    public IActionResult Login([FromBody] UserLoginDto userDto)
    {
        IActionResult response = Unauthorized();

        User? authenticatedUser = this.AuthenticateUser(userDto);
        if (authenticatedUser is not null)
        {
            string tokenString = GenerateJsonWebToken(authenticatedUser);
            return Ok(new { token = tokenString });
        }

        return response;
    }

    private User? AuthenticateUser(UserLoginDto loginUserData)
    {
        User? user = null;

        // Validate the User Credentials and EAGER LOAD the Role data
        user = _dbContext.Users
                         .Include(u => u.Role)
                         .FirstOrDefault(u => u.Email.Equals(loginUserData.Email));

        // It's good practice to handle the case where the user is found but maybe the Role association is somehow missing
        if (user != null && user.Role == null)
        {
            user.Role = new Role() { Id = 0, Type = "User" };
        }

        if (user == null)
        {
            return null; // User not found! 
        }

        // Verify the hashed password
        var result = _passwordHasher.VerifyHashedPassword(user, user.Password, loginUserData.Password);

        if (result == PasswordVerificationResult.Success || result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            return user; // Authentication successful
        }
        else
        {
            return null; // Authentication failed
        }
    }

    private string GenerateJsonWebToken(User userInfo)
    {
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Api:Key"]));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);
        string userRole = userInfo.Role.Type;

        // --- Add the Claims List Here ---
        var claims = new[]
        {
            // Use standard ClaimTypes.Name for the user principal name
            new Claim(ClaimTypes.Name, userInfo.Email), 
            
            // You can add the full name if you want, using a different claim type
            new Claim("FullName", $"{userInfo.FirstName} {userInfo.LastName}"),
            
            // Add email claim
            new Claim(ClaimTypes.Email, userInfo.Email),
            
            // Add roles here
            new Claim(ClaimTypes.Role, userRole)
        };

        var token = new JwtSecurityToken(
            _configuration["Api:Issuer"],
            _configuration["Api:Issuer"],
            claims,
            expires: DateTime.Now.AddMinutes(120),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}