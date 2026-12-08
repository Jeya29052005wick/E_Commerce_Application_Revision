using E_Commerce_Application_Revision.Interfaces.Repositories;
using E_Commerce_Application_Revision.Models;
using Microsoft.AspNetCore.Identity;

namespace E_Commerce_Application_Revision.Data;

public static class DbSeeder
{
    public static async Task SeedAdminAsync(
        IServiceProvider services,
        IConfiguration configuration,
        ILogger logger)
    {
        var email = configuration["SeedAdmin:Email"];
        var password = configuration["SeedAdmin:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            logger.LogWarning(
                "Development admin seeding is skipped because SeedAdmin:Email and SeedAdmin:Password are not configured.");
            return;
        }

        var userRepository = services.GetRequiredService<IUserRepository>();
        if (await userRepository.EmailExistsAsync(email))
        {
            return;
        }

        var user = new User
        {
            FullName = "Application Administrator",
            Email = email.Trim().ToUpperInvariant(),
            Role = "Admin",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var passwordHasher = services.GetRequiredService<IPasswordHasher<User>>();
        user.PasswordHash = passwordHasher.HashPassword(user, password);

        await userRepository.AddAsync(user);
        await userRepository.SaveChangesAsync();
    }
}
