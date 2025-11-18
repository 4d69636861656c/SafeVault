namespace SafeVault.Shared.DTOs;

public record UserDto(int Id, string Email, string Password, string FirstName, string LastName, string Address);