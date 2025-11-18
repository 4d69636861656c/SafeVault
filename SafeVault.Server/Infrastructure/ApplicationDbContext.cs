using Microsoft.EntityFrameworkCore;
using SafeVault.Shared.Models;

namespace SafeVault.Server.Infrastructure;

public class ApplicationDbContext : DbContext
{
    public DbSet<User> Users { get; set; }

    public DbSet<Role> Roles { get; set; }

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : base(options)
    { }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
      base.OnModelCreating(modelBuilder);

      modelBuilder.Entity<Role>(entity =>
      {
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Type).IsRequired();
      });

      modelBuilder.Entity<User>(entity =>
      {
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Email).IsRequired();
        entity.Property(e => e.Password).IsRequired();
        entity.HasOne(d => d.Role)
          .WithMany(p => p.Users);
      });
    }
}