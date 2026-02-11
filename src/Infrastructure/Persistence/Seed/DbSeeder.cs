using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Persistence.Seed;

public static class DbSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context, ILogger logger, CancellationToken cancellationToken = default)
    {
        if (await context.Roles.AnyAsync(cancellationToken))
            return;

        logger.LogInformation("Seeding database with default roles.");
        context.Roles.AddRange(
            new Role { Name = "Admin", Description = "Administrator with full access" },
            new Role { Name = "User", Description = "Standard user" });
        await context.SaveChangesAsync(cancellationToken);
    }
}
