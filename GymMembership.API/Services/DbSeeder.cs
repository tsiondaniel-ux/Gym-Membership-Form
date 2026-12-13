using GymMembership.Data.Context;
using GymMembership.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GymMembership.API.Services
{
    /// <summary>
    /// Seeds initial required records (such as the default administrator) on startup.
    /// </summary>
    public static class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Admins>>();

            if (!await context.Admins.AnyAsync())
            {
                var defaultAdmin = new Admins
                {
                    FullName = "System Administrator",
                    Username = "admin",
                    Email = "admin@gym.com",
                    Phone = "+251 941 111 111",
                    Role = "Admin",
                    IsActive = true
                };

                defaultAdmin.PasswordHash = passwordHasher.HashPassword(defaultAdmin, "admin123");

                context.Admins.Add(defaultAdmin);
                await context.SaveChangesAsync();
            }
        }
    }
}
