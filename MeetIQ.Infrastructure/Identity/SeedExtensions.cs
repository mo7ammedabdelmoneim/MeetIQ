using MeetIQ.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MeetIQ.Infrastructure.Identity
{
    public static class SeedExtensions
    {
        public static async Task SeedIdentityAsync(this IServiceProvider services)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var configuration = services.GetRequiredService<IConfiguration>();
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(UserSeeder));

            await RoleSeeder.SeedAsync(roleManager);
            await UserSeeder.SeedAdminAsync(userManager, configuration, logger);
        }
    }
}
