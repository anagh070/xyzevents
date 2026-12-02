using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace EventManagement.Infrastructure.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, IPasswordHasher<User> hasher, IConfiguration config)
    {
        var adminEmail = (config["SeedAdmin:Email"] ?? "admin@xyzevents.com").Trim().ToLowerInvariant();
        var adminPassword = config["SeedAdmin:Password"] ?? "Admin@123!";
        var adminName = config["SeedAdmin:Name"] ?? "Super Admin";

        var adminExists = await db.Users.AnyAsync(u => u.Role == UserRole.SuperAdmin);
        if (!adminExists)
        {
            var admin = new User
            {
                Id = Guid.NewGuid(),
                Name = adminName,
                Email = adminEmail,
                Role = UserRole.SuperAdmin
            };
            admin.PasswordHash = hasher.HashPassword(admin, adminPassword);
            db.Users.Add(admin);
            await db.SaveChangesAsync();
        }
    }
}
