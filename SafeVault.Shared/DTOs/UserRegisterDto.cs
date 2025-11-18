namespace SafeVault.Shared.DTOs;

public record UserRegisterDto(string Email, string Password, string FirstName, string LastName, string Address);