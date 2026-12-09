using IskoRent.Constants;
using IskoRent.Data;
using IskoRent.Helpers;
using IskoRent.Models;
using IskoRent.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoRent.Controllers
{
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.StallPersonnel}")]
    public class EquipmentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public EquipmentController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Equipment
        [HttpGet]
        public async Task<IActionResult> Index(
            string? searchTerm,
            int? categoryId,
            int? stallId,
            bool showInactive = false)
        {
            var (user, isAdmin, assignedStallId) = await GetUserAccessContextAsync();
            if (user == null)
            {
                return Challenge();
            }

            var categories = await _context.EquipmentCategories
                .AsNoTracking()
                .OrderBy(c => c.CategoryName)
                .ToListAsync();

            var stalls = isAdmin
                ? await _context.Stalls
                    .AsNoTracking()
                    .OrderBy(s => s.StallName)
                    .ToListAsync()
                : new List<Stall>();

            string? assignedStallName = null;
            if (!isAdmin)
            {
                if (!assignedStallId.HasValue)
                {
                    return View(new EquipmentManagementViewModel
                    {
                        IsAdmin = false,
                        HasAssignedStall = false,
                        Categories = categories
                    });
                }

                assignedStallName = await _context.Stalls
                    .AsNoTracking()
                    .Where(s => s.StallId == assignedStallId.Value)
                    .Select(s => s.StallName)
                    .FirstOrDefaultAsync();
            }

            var query = _context.Equipment
                .AsNoTracking()
                .Include(e => e.Stall)
                .Include(e => e.Category)
                .AsQueryable();

            if (!isAdmin)
            {
                query = query.Where(e => e.StallId == assignedStallId!.Value);
            }
            else if (stallId.HasValue)
            {
                query = query.Where(e => e.StallId == stallId.Value);
            }

            if (!showInactive)
            {
                query = query.Where(e => e.IsActive);
            }

            if (categoryId.HasValue)
            {
                query = query.Where(e => e.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();
                query = query.Where(e =>
                    e.EquipmentName.Contains(term) ||
                    (e.Description != null && e.Description.Contains(term)) ||
                    e.Category.CategoryName.Contains(term) ||
                    e.Stall.StallName.Contains(term));
            }

            var items = await query
                .OrderByDescending(e => e.IsActive)
                .ThenBy(e => e.EquipmentName)
                .Select(e => new EquipmentListItemViewModel
                {
                    EquipmentId = e.EquipmentId,
                    EquipmentName = e.EquipmentName,
                    Description = e.Description,
                    StallName = e.Stall.StallName,
                    CategoryName = e.Category.CategoryName,
                    TotalQuantity = e.TotalQuantity,
                    AvailableQuantity = e.AvailableQuantity,
                    ConditionStatus = e.ConditionStatus ?? "Good",
                    IsActive = e.IsActive,
                    CreatedAt = e.CreatedAt,
                    UpdatedAt = e.UpdatedAt
                })
                .ToListAsync();

            var model = new EquipmentManagementViewModel
            {
                SearchTerm = searchTerm,
                CategoryId = categoryId,
                StallId = isAdmin ? stallId : assignedStallId,
                ShowInactive = showInactive,
                IsAdmin = isAdmin,
                HasAssignedStall = isAdmin || assignedStallId.HasValue,
                AssignedStallName = assignedStallName,
                Items = items,
                Categories = categories,
                Stalls = stalls
            };

            return View(model);
        }

        // GET: /Equipment/Details/1
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var (user, isAdmin, assignedStallId) = await GetUserAccessContextAsync();
            if (user == null)
            {
                return Challenge();
            }

            var equipment = await _context.Equipment
                .AsNoTracking()
                .Include(e => e.Stall)
                .Include(e => e.Category)
                .FirstOrDefaultAsync(e => e.EquipmentId == id);

            if (equipment == null)
            {
                return NotFound();
            }

            if (!isAdmin && equipment.StallId != assignedStallId)
            {
                return Forbid();
            }

            return View(equipment);
        }

        // GET: /Equipment/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var (user, isAdmin, assignedStallId) = await GetUserAccessContextAsync();
            if (user == null)
            {
                return Challenge();
            }

            if (!isAdmin && !assignedStallId.HasValue)
            {
                TempData["ErrorMessage"] =
                    "Your account is not assigned to an active stall. Please contact an administrator.";
                return RedirectToAction(nameof(Index));
            }

            var model = new EquipmentViewModel
            {
                TotalQuantity = 1,
                AvailableQuantity = 1,
                ConditionStatus = "Good",
                IsActive = true
            };

            if (!isAdmin && assignedStallId.HasValue)
            {
                var stall = await _context.Stalls
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.StallId == assignedStallId.Value);

                if (stall == null || !stall.IsActive)
                {
                    TempData["ErrorMessage"] =
                        "Your assigned stall is currently inactive or unavailable.";
                    return RedirectToAction(nameof(Index));
                }

                model.StallId = stall.StallId;
                model.IsStallLocked = true;
                model.LockedStallName = stall.StallName;
            }

            await PopulateDropdownsAsync(isAdmin);
            return View(model);
        }

        // POST: /Equipment/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EquipmentViewModel model)
        {
            var (user, isAdmin, assignedStallId) = await GetUserAccessContextAsync();
            if (user == null)
            {
                return Challenge();
            }

            if (!isAdmin)
            {
                if (!assignedStallId.HasValue)
                {
                    TempData["ErrorMessage"] =
                        "Your account is not assigned to an active stall.";
                    return RedirectToAction(nameof(Index));
                }

                model.StallId = assignedStallId.Value;
                model.IsStallLocked = true;
                model.LockedStallName = await _context.Stalls
                    .AsNoTracking()
                    .Where(s => s.StallId == assignedStallId.Value)
                    .Select(s => s.StallName)
                    .FirstOrDefaultAsync();
            }

            await ValidateEquipmentModelAsync(model, requireActiveStall: true);

            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync(isAdmin);
                return View(model);
            }

            var equipment = new Equipment
            {
                StallId = model.StallId,
                CategoryId = model.CategoryId,
                EquipmentName = model.EquipmentName.Trim(),
                Description = string.IsNullOrWhiteSpace(model.Description)
                    ? null
                    : model.Description.Trim(),
                TotalQuantity = model.TotalQuantity,
                AvailableQuantity = model.AvailableQuantity,
                ConditionStatus = model.ConditionStatus.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Equipment.Add(equipment);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                $"Equipment '{equipment.EquipmentName}' created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // GET: /Equipment/Edit/1
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var (user, isAdmin, assignedStallId) = await GetUserAccessContextAsync();
            if (user == null)
            {
                return Challenge();
            }

            var equipment = await _context.Equipment
                .Include(e => e.Stall)
                .FirstOrDefaultAsync(e => e.EquipmentId == id);

            if (equipment == null)
            {
                return NotFound();
            }

            if (!isAdmin && equipment.StallId != assignedStallId)
            {
                return Forbid();
            }

            var model = new EquipmentViewModel
            {
                EquipmentId = equipment.EquipmentId,
                StallId = equipment.StallId,
                CategoryId = equipment.CategoryId,
                EquipmentName = equipment.EquipmentName,
                Description = equipment.Description,
                TotalQuantity = equipment.TotalQuantity,
                AvailableQuantity = equipment.AvailableQuantity,
                ConditionStatus = equipment.ConditionStatus ?? "Good",
                IsActive = equipment.IsActive,
                IsStallLocked = !isAdmin,
                LockedStallName = equipment.Stall.StallName
            };

            await PopulateDropdownsAsync(isAdmin, equipment.StallId);
            return View(model);
        }

        // POST: /Equipment/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EquipmentViewModel model)
        {
            var (user, isAdmin, assignedStallId) = await GetUserAccessContextAsync();
            if (user == null)
            {
                return Challenge();
            }

            var equipment = await _context.Equipment
                .Include(e => e.Stall)
                .FirstOrDefaultAsync(e => e.EquipmentId == model.EquipmentId);

            if (equipment == null)
            {
                return NotFound();
            }

            if (!isAdmin && equipment.StallId != assignedStallId)
            {
                return Forbid();
            }

            if (!isAdmin)
            {
                model.StallId = equipment.StallId;
                model.IsStallLocked = true;
                model.LockedStallName = equipment.Stall.StallName;
            }

            await ValidateEquipmentModelAsync(
                model,
                requireActiveStall: model.StallId != equipment.StallId);

            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync(isAdmin, equipment.StallId);
                return View(model);
            }

            equipment.StallId = model.StallId;
            equipment.CategoryId = model.CategoryId;
            equipment.EquipmentName = model.EquipmentName.Trim();
            equipment.Description = string.IsNullOrWhiteSpace(model.Description)
                ? null
                : model.Description.Trim();
            equipment.TotalQuantity = model.TotalQuantity;
            equipment.AvailableQuantity = model.AvailableQuantity;
            equipment.ConditionStatus = model.ConditionStatus.Trim();
            equipment.IsActive = model.IsActive;
            equipment.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                $"Equipment '{equipment.EquipmentName}' updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // GET: /Equipment/Delete/1
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var (user, isAdmin, assignedStallId) = await GetUserAccessContextAsync();
            if (user == null)
            {
                return Challenge();
            }

            var equipment = await _context.Equipment
                .AsNoTracking()
                .Include(e => e.Stall)
                .Include(e => e.Category)
                .FirstOrDefaultAsync(e => e.EquipmentId == id);

            if (equipment == null)
            {
                return NotFound();
            }

            if (!isAdmin && equipment.StallId != assignedStallId)
            {
                return Forbid();
            }

            return View(equipment);
        }

        // POST: /Equipment/Delete/1 (Soft Delete via IsActive)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var (user, isAdmin, assignedStallId) = await GetUserAccessContextAsync();
            if (user == null)
            {
                return Challenge();
            }

            var equipment = await _context.Equipment.FindAsync(id);
            if (equipment == null)
            {
                return NotFound();
            }

            if (!isAdmin && equipment.StallId != assignedStallId)
            {
                return Forbid();
            }

            equipment.IsActive = false;
            equipment.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                $"Equipment '{equipment.EquipmentName}' has been deactivated.";

            return RedirectToAction(nameof(Index));
        }

        // POST: /Equipment/Restore/1
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int id)
        {
            var (user, isAdmin, assignedStallId) = await GetUserAccessContextAsync();
            if (user == null)
            {
                return Challenge();
            }

            var equipment = await _context.Equipment.FindAsync(id);
            if (equipment == null)
            {
                return NotFound();
            }

            if (!isAdmin && equipment.StallId != assignedStallId)
            {
                return Forbid();
            }

            equipment.IsActive = true;
            equipment.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                $"Equipment '{equipment.EquipmentName}' has been reactivated.";

            return RedirectToAction(nameof(Index), new { showInactive = true });
        }

        // ==========================================
        // HELPER METHODS
        // ==========================================

        private async Task<(ApplicationUser? User, bool IsAdmin, int? AssignedStallId)>
            GetUserAccessContextAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return (null, false, null);
            }

            var isAdmin = await _userManager.IsInRoleAsync(user, AppRoles.Admin);
            return (user, isAdmin, user.StallId);
        }

        private async Task ValidateEquipmentModelAsync(
            EquipmentViewModel model,
            bool requireActiveStall)
        {
            if (model.AvailableQuantity > model.TotalQuantity)
            {
                ModelState.AddModelError(
                    nameof(model.AvailableQuantity),
                    "Available quantity cannot exceed total quantity.");
            }

            if (!EquipmentAvailabilityHelper.ConditionStatuses.Contains(
                model.ConditionStatus.Trim(),
                StringComparer.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(
                    nameof(model.ConditionStatus),
                    "Please select a valid condition status.");
            }

            var stallExists = await _context.Stalls
                .AsNoTracking()
                .AnyAsync(s => s.StallId == model.StallId && (!requireActiveStall || s.IsActive));

            if (!stallExists)
            {
                ModelState.AddModelError(
                    nameof(model.StallId),
                    "Please select a valid active stall.");
            }

            var categoryExists = await _context.EquipmentCategories
                .AsNoTracking()
                .AnyAsync(c => c.CategoryId == model.CategoryId);

            if (!categoryExists)
            {
                ModelState.AddModelError(
                    nameof(model.CategoryId),
                    "Please select a valid equipment category.");
            }
        }

        private async Task PopulateDropdownsAsync(
            bool isAdmin,
            int? includeStallId = null)
        {
            ViewBag.Categories = await _context.EquipmentCategories
                .AsNoTracking()
                .OrderBy(c => c.CategoryName)
                .ToListAsync();

            if (isAdmin)
            {
                ViewBag.Stalls = await _context.Stalls
                    .AsNoTracking()
                    .Where(s => s.IsActive || (includeStallId.HasValue && s.StallId == includeStallId.Value))
                    .OrderBy(s => s.StallName)
                    .ToListAsync();
            }

            ViewBag.ConditionStatuses = EquipmentAvailabilityHelper.ConditionStatuses;
        }
    }
}
