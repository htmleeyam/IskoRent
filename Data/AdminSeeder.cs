using IskoRent.Models;
using Microsoft.AspNetCore.Identity;

namespace IskoRent.Data
{
    public static class AdminSeeder
    {
        public static async Task SeedAdminAsync(
            IServiceProvider serviceProvider,
            IConfiguration configuration)
        {
            var email = configuration["AdminBootstrap:Email"];
            var fullName = configuration["AdminBootstrap:FullName"];
            var password = configuration["AdminBootstrap:Password"];

            // Skip bootstrap if no credentials are configured.
            if (string.IsNullOrWhiteSpace(email)
                && string.IsNullOrWhiteSpace(fullName)
                && string.IsNullOrWhiteSpace(password))
            {
                return;
            }

            // Require all three configuration values.
            if (string.IsNullOrWhiteSpace(email)
                || string.IsNullOrWhiteSpace(fullName)
                || string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "Admin bootstrap configuration is incomplete."
                );
            }

            using var scope = serviceProvider.CreateScope();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var user = await userManager.FindByEmailAsync(email.Trim());

            if (user != null)
            {
                if (!await userManager.IsInRoleAsync(user, "Admin"))
                {
                    throw new InvalidOperationException(
                        "The configured Admin email already belongs to a non-Admin account. Use a separate Admin email."
                    );
                }

                // The initial Admin already exists.
                return;
            }

            var admin = new ApplicationUser
            {
                UserName = email.Trim(),
                Email = email.Trim(),
                EmailConfirmed = true,
                FullName = fullName.Trim(),
                StudentNumber = null,
                StallId = null,
                IsActive = true
            };

            var createResult = await userManager.CreateAsync(
                admin,
                password
            );

            if (!createResult.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    createResult.Errors.Select(e => e.Description)
                );

                throw new InvalidOperationException(
                    $"Failed to create initial Admin: {errors}"
                );
            }

            var roleResult = await userManager.AddToRoleAsync(
                admin,
                "Admin"
            );

            if (!roleResult.Succeeded)
            {
                await userManager.DeleteAsync(admin);

                var errors = string.Join(
                    "; ",
                    roleResult.Errors.Select(e => e.Description)
                );

                throw new InvalidOperationException(
                    $"Failed to assign Admin role: {errors}"
                );
            }
        }
    }
}