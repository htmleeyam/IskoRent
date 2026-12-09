using IskoRent.Models;
using Microsoft.EntityFrameworkCore;

namespace IskoRent.Data
{
    public static class EquipmentCategorySeeder
    {
        public static async Task SeedCategoriesAsync(
            IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // Avoid inserting duplicate sample categories.
            if (await context.EquipmentCategories.AnyAsync())
            {
                return;
            }

            var sampleCategories = new List<EquipmentCategory>
            {
                new EquipmentCategory
                {
                    CategoryName = "Audio Equipment",
                    Description =
                        "Microphones, speakers, amplifiers, and sound mixers."
                },
                new EquipmentCategory
                {
                    CategoryName = "Visual Equipment",
                    Description =
                        "Projectors, projection screens, cameras, and tripods."
                },
                new EquipmentCategory
                {
                    CategoryName = "Cables & Accessories",
                    Description =
                        "HDMI cables, extension cords, power strips, and adapters."
                },
                new EquipmentCategory
                {
                    CategoryName = "Lighting Equipment",
                    Description =
                        "Stage lights, LED panels, spotlights, and light stands."
                },
                new EquipmentCategory
                {
                    CategoryName = "Event & Presentation Gear",
                    Description =
                        "Podiums, whiteboards, easels, and presentation clickers."
                }
            };

            await context.EquipmentCategories.AddRangeAsync(sampleCategories);
            await context.SaveChangesAsync();
        }
    }
}
