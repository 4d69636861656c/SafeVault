using System.ComponentModel.DataAnnotations;

namespace SafeVault.Shared.Models;

public class Role
{
    [Key]
    [Required]
    public int Id { get; set; }

    [Required]
    public string Type { get; set; }

    public virtual ICollection<User> Users { get; set; }
}