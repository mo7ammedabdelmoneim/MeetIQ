using MeetIQ.Application.Common.Constants;
using MeetIQ.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MeetIQ.Infrastructure.Identity
{
    public static class UserSeeder
    {
        public static async Task SeedAdminAsync(
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration,
            ILogger logger)
        {
            var section = configuration.GetSection("SeedAdmin");
            var email = section["Email"];
            var password = section["Password"];
            var fullName = section["FullName"];

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                logger.LogInformation("Admin seeding skipped because SeedAdmin:Email or SeedAdmin:Password is not configured.");
                return;
            }

            var user = await userManager.FindByEmailAsync(email);

            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName ?? string.Empty
                };

                var createResult = await userManager.CreateAsync(user, password);
                if (!createResult.Succeeded)
                {
                    logger.LogError("Admin seeding failed: {Errors}",
                        string.Join("; ", createResult.Errors.Select(e => e.Description)));
                    return;
                }

            }
        }
    }
}
