using IskoRent.Constants;
using Microsoft.AspNetCore.Identity;

namespace IskoRent.Data
{
    public static class IdentitySeeder
    {
        public static async Task SeedRolesAsync(
            IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();

            var roleManager = scope.ServiceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            string[] roles =
            {
                AppRoles.Student,
                AppRoles.StallPersonnel,
                AppRoles.Admin
            };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var result = await roleManager.CreateAsync(
                        new IdentityRole(role)
                    );

                    if (!result.Succeeded)
                    {
                        var errors = string.Join(
                            "; ",
                            result.Errors.Select(e => e.Description)
                        );

                        throw new InvalidOperationException(
                            $"Failed to create role '{role}': {errors}"
                        );
                    }
                }
            }
        }
    }
}