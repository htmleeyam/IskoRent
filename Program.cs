using IskoRent.Constants;
using IskoRent.Data;
using IskoRent.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Database connection
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Identity configuration
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 8;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Configure authentication paths
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// Role-based authorization policies
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AppPolicies.StudentOnly, policy =>
        policy.RequireAuthenticatedUser()
              .RequireRole(AppRoles.Student));

    options.AddPolicy(AppPolicies.StallPersonnelOnly, policy =>
        policy.RequireAuthenticatedUser()
              .RequireRole(AppRoles.StallPersonnel));

    options.AddPolicy(AppPolicies.AdminOnly, policy =>
        policy.RequireAuthenticatedUser()
              .RequireRole(AppRoles.Admin));
});

builder.Services.AddControllersWithViews();

var app = builder.Build();

// Create roles if they do not exist
await IdentitySeeder.SeedRolesAsync(app.Services);

// Create initial Admin account if configured
await AdminSeeder.SeedAdminAsync(
    app.Services,
    app.Configuration
);

await StallSeeder.SeedStallsAsync(app.Services);

await EquipmentCategorySeeder.SeedCategoriesAsync(app.Services);

// HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();

// Force users with temporary passwords to change them first.
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        var userManager = context.RequestServices
            .GetRequiredService<UserManager<ApplicationUser>>();

        var user = await userManager.GetUserAsync(context.User);

        var path = context.Request.Path;

        bool isAllowedPath =
            path.StartsWithSegments("/Account/ChangePassword") ||
            path.StartsWithSegments("/Account/Logout");

        if (user != null &&
            user.MustChangePassword &&
            !isAllowedPath)
        {
            context.Response.Redirect("/Account/ChangePassword");
            return;
        }
    }

    await next();
});

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();