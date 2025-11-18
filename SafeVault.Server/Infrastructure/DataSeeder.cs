using Microsoft.EntityFrameworkCore;
using SafeVault.Shared.Models;
using Microsoft.AspNetCore.Identity; // Needed for IPasswordHasher
using Microsoft.Extensions.DependencyInjection; // Needed for GetRequiredService

namespace SafeVault.Server.Infrastructure;

public static class DataSeeder
{
    public static void Initialize(IServiceProvider serviceProvider)
    {
        using (var context = new ApplicationDbContext(
            serviceProvider.GetRequiredService<
                DbContextOptions<ApplicationDbContext>>()))
        {
            if (!context.Roles.Any())
            {
                ICollection<Role> roles = new List<Role>()
                {
                    new Role () { Type = "User", },
                    new Role () { Type = "Manager" },
                    new Role () { Type = "Admin" }
                };

                context.Roles.AddRange(roles);
                context.SaveChanges(); 
            }

            if (!context.Users.Any())
            {
                // Resolve the IPasswordHasher<User> service from the service provider
                var passwordHasher = serviceProvider.GetRequiredService<IPasswordHasher<User>>();

                // Fetch the roles from the DB to ensure they have IDs
                var rolesInDb = context.Roles.ToList();

                ICollection<User> users = new List<User>()
                {
                    new User() { Email = "regularuser1@regularemail.com", Password = "jk1fshjfg@12hdfkjshkgHJJHgKHJKH", FirstName = "Regular", LastName = "User", Role = rolesInDb.First(r => r.Type == "User") },
                    new User() { Email = "regularuser2@regularemail.com", Password = "jk2fshjfg@12hdfkjshkgHJJHgKHJKH", FirstName = "Regular", LastName = "User 2", Role = rolesInDb.First(r => r.Type == "User") },
                    new User() { Email = "regularuser3@regularemail.com", Password = "jk3fshjfg@12hdfkjshkgHJJHgKHJKH", FirstName = "Regular", LastName = "User 3", Role = rolesInDb.First(r => r.Type == "User") },
                    new User() { Email = "regularuser4@regularemail.com", Password = "jk4fshjfg@12hdfkjshkgHJJHgKHJKH", FirstName = "Regular", LastName = "User 4", Role = rolesInDb.First(r => r.Type == "User") },
                    new User() { Email = "manager@regularemail.com", Password = "jk5fshjfg@12hdfkjshkgHJJHgKHJKH", FirstName = "Man", LastName = "Ager", Role = rolesInDb.First(r => r.Type == "Manager") },
                    new User() { Email = "administrator@regularemail.com", Password = "jk6fshjfg@12hdfkjshkgHJJHgKHJKH", FirstName = "Admi", LastName = "Nistrator", Role = rolesInDb.First(r => r.Type == "Admin") }
                };

                // Iterate through the users and hash their passwords before adding to context
                foreach (var user in users)
                {
                    // Hash the password using the resolved service
                    user.Password = passwordHasher.HashPassword(user, user.Password);
                }

                context.Users.AddRange(users);

                context.SaveChanges();
            }
        }
    }
}