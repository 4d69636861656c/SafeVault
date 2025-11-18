using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace SafeVault.Shared.Models;

public class User
{
    [Key]
    [Required]
    public int Id { get; set; }

    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    [Required]
    [MaxLength(100)]
    [EmailAddress]
    public required string Email { get; set; }

    [Required]
    [PasswordPropertyText]
    public required string Password { get; set; }

    public string? Address { get; set; }

    public virtual Role Role { get; set; }
}