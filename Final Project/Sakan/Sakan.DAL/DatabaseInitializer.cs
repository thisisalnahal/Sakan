using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sakan.DAL.Constants;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.ApplicationUser;
using Sakan.DAL.Seeders;
using Sakan.DAL.Enums.Listing;
using Sakan.DAL.Enums.ListingPrice;
using Sakan.DAL.Enums.Booking;
using System.Text.Json;
using Sakan.DAL.Enums.AvailabilityBlock;

namespace Sakan.DAL
{
    public static class DatabaseInitializer
    {
        // Called from Program.cs in Development only.
        public static void InitializeDatabase(this IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var sp = scope.ServiceProvider;

            sp.GetRequiredService<ApplicationDbContext>().Database.Migrate();

            SeedRoles(sp);
            SeedAdmin(sp);
            DemoDataSeeder.Run(sp);
        }

        private static void SeedRoles(IServiceProvider sp)
        {
            var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();

            foreach (var role in new[] { Roles.Admin, Roles.Host, Roles.Guest })
            {
                if (!roleManager.RoleExistsAsync(role).GetAwaiter().GetResult())
                    roleManager.CreateAsync(new IdentityRole(role)).GetAwaiter().GetResult();
            }
        }

        // First admin comes from appsettings: Seed:AdminEmail and Seed:AdminPassword.
        private static void SeedAdmin(IServiceProvider sp)
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var email = config["Seed:AdminEmail"];
            var password = config["Seed:AdminPassword"];
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                return;

            var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
            if (userManager.FindByEmailAsync(email).GetAwaiter().GetResult() != null)
                return;

            var admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = "System Admin",
                DisplayName = "Admin",
                Gender = Gender.Male,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = userManager.CreateAsync(admin, password).GetAwaiter().GetResult();
            if (result.Succeeded)
                userManager.AddToRoleAsync(admin, Roles.Admin).GetAwaiter().GetResult();
        }
    }
}