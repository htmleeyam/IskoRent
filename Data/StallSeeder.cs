using IskoRent.Models;
using Microsoft.EntityFrameworkCore;

namespace IskoRent.Data
{
    public static class StallSeeder
    {
        public static async Task SeedStallsAsync(
            IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // Avoid inserting duplicate sample stalls.
            if (await context.Stalls.AnyAsync())
            {
                return;
            }

            var sampleStalls = new List<Stall>
            {
                new Stall
                {
                    StallName = "Lagoon Stall 1",
                    LocationDescription =
                        "PUP Lagoon - Sample Location A",
                    ContactNumber = "09170000001",
                    IsActive = true
                },
                new Stall
                {
                    StallName = "Lagoon Stall 2",
                    LocationDescription =
                        "PUP Lagoon - Sample Location B",
                    ContactNumber = "09170000002",
                    IsActive = true
                },
                new Stall
                {
                    StallName = "Lagoon Stall 3",
                    LocationDescription =
                        "PUP Lagoon - Sample Location C",
                    ContactNumber = "09170000003",
                    IsActive = true
                }
            };

            await context.Stalls.AddRangeAsync(sampleStalls);
            await context.SaveChangesAsync();
        }
    }
}
