
using IskoRent.Constants;
using IskoRent.Data;
using IskoRent.Models;
using IskoRent.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace IskoRent.Controllers
{
    [Authorize(Policy = AppPolicies.AdminOnly)]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ==========================================
        // STALL MANAGEMENT
        // ==========================================

        // GET: /Admin/Stalls
        [HttpGet]
        public async Task<IActionResult> Stalls()
        {
            var stalls = await _context.Stalls
                .AsNoTracking()
                .OrderBy(s => s.StallName)
                .ToListAsync();

            return View(stalls);
        }

        // GET: /Admin/CreateStall
        [HttpGet]
        public IActionResult CreateStall()
        {
            return View();
        }

        // POST: /Admin/CreateStall
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateStall(
            StallViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var stall = new Stall
            {
                StallName = model.StallName.Trim(),
                LocationDescription =
                    model.LocationDescription?.Trim(),
                ContactNumber = model.ContactNumber?.Trim(),
                IsActive = true
            };

            _context.Stalls.Add(stall);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Stall created successfully.";

            return RedirectToAction(nameof(Stalls));
        }

        // GET: /Admin/EditStall/1
        [HttpGet]
        public async Task<IActionResult> EditStall(int id)
        {
            var stall = await _context.Stalls.FindAsync(id);

            if (stall == null)
            {
                return NotFound();
            }

            var model = new StallViewModel
            {
                StallId = stall.StallId,
                StallName = stall.StallName,
                LocationDescription = stall.LocationDescription,
                ContactNumber = stall.ContactNumber,
                IsActive = stall.IsActive
            };

            return View(model);
        }

        // POST: /Admin/EditStall
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditStall(
            StallViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var stall = await _context.Stalls.FindAsync(
                model.StallId
            );

            if (stall == null)
            {
                return NotFound();
            }

            stall.StallName = model.StallName.Trim();
            stall.LocationDescription =
                model.LocationDescription?.Trim();
            stall.ContactNumber = model.ContactNumber?.Trim();
            stall.IsActive = model.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Stall updated successfully.";

            return RedirectToAction(nameof(Stalls));
        }

        // POST: /Admin/ToggleStallStatus/1
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStallStatus(int id)
        {
            var stall = await _context.Stalls.FindAsync(id);

            if (stall == null)
            {
                return NotFound();
            }

            stall.IsActive = !stall.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                $"Stall {(stall.IsActive ? "activated" : "deactivated")} successfully.";

            return RedirectToAction(nameof(Stalls));
        }

        // ==========================================
        // USER MANAGEMENT
        // ==========================================

        // GET: /Admin/Users
        [HttpGet]
        public async Task<IActionResult> Users(string? searchTerm)
        {
            var query = _userManager.Users
                .Include(u => u.Stall)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();

                query = query.Where(u =>
                    u.FullName.Contains(term) ||
                    (u.Email != null && u.Email.Contains(term))
                );
            }

            var users = await query
                .OrderBy(u => u.FullName)
                .ToListAsync();

            var model = new UserManagementViewModel
            {
                SearchTerm = searchTerm
            };

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);

                model.Users.Add(new UserListItemViewModel
                {
                    UserId = user.Id,
                    FullName = user.FullName,
                    Email = user.Email ?? string.Empty,
                    Role = roles.FirstOrDefault() ?? "No Role",
                    StallName = user.Stall?.StallName,
                    IsActive = user.IsActive,
                    CreatedAt = user.CreatedAt
                });
            }

            return View(model);
        }

        // GET: /Admin/CreatePersonnel
        [HttpGet]
        public async Task<IActionResult> CreatePersonnel()
        {
            await LoadActiveStallsAsync();

            return View();
        }

        // POST: /Admin/CreatePersonnel
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePersonnel(
            CreatePersonnelViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadActiveStallsAsync();
                return View(model);
            }

            // Verify that the selected stall exists and is active.
            var stall = await _context.Stalls.FirstOrDefaultAsync(
                s => s.StallId == model.StallId && s.IsActive
            );

            if (stall == null)
            {
                ModelState.AddModelError(
                    nameof(model.StallId),
                    "Please select a valid active stall."
                );

                await LoadActiveStallsAsync();
                return View(model);
            }

            var email = model.Email.Trim();

            // Generate a secure temporary password.
            var temporaryPassword = GenerateTemporaryPassword();

            var personnel = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = model.FullName.Trim(),
                StudentNumber = null,
                StallId = stall.StallId,
                IsActive = true,
                MustChangePassword = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(
                personnel,
                temporaryPassword
            );

            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description
                    );
                }

                await LoadActiveStallsAsync();
                return View(model);
            }

            // Automatically assign the StallPersonnel role.
            var roleResult = await _userManager.AddToRoleAsync(
                personnel,
                AppRoles.StallPersonnel
            );

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(personnel);

                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description
                    );
                }

                await LoadActiveStallsAsync();
                return View(model);
            }

            // Keep the generated password temporarily for the
            // Admin's one-time display on the Users page.
            TempData["NewPersonnelEmail"] = personnel.Email;
            TempData["TemporaryPassword"] = temporaryPassword;

            TempData["SuccessMessage"] =
                "Stall Personnel account created successfully.";

            return RedirectToAction(nameof(Users));
        }

        // ==========================================
        // HELPER METHODS
        // ==========================================

        private async Task LoadActiveStallsAsync()
        {
            ViewBag.Stalls = await _context.Stalls
                .AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.StallName)
                .ToListAsync();
        }

        private static string GenerateTemporaryPassword()
        {
            const string uppercase =
                "ABCDEFGHJKLMNPQRSTUVWXYZ";

            const string lowercase =
                "abcdefghijkmnopqrstuvwxyz";

            const string digits =
                "23456789";

            const string special =
                "!@#$%&*?";

            const string allCharacters =
                uppercase + lowercase + digits + special;

            var password = new char[16];

            // Guarantee at least one character from each group.
            password[0] = GetRandomCharacter(uppercase);
            password[1] = GetRandomCharacter(lowercase);
            password[2] = GetRandomCharacter(digits);
            password[3] = GetRandomCharacter(special);

            // Fill the remaining positions.
            for (int i = 4; i < password.Length; i++)
            {
                password[i] = GetRandomCharacter(allCharacters);
            }

            // Securely shuffle the password characters.
            for (int i = password.Length - 1; i > 0; i--)
            {
                int j = RandomNumberGenerator.GetInt32(i + 1);

                (password[i], password[j]) =
                    (password[j], password[i]);
            }

            return new string(password);
        }

        private static char GetRandomCharacter(string characters)
        {
            int index = RandomNumberGenerator.GetInt32(
                characters.Length
            );

            return characters[index];
        }
    }
}
