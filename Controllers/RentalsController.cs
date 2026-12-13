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
    [Authorize(Policy = AppPolicies.StudentOnly)]
    public class RentalsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public RentalsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Rentals
        [HttpGet]
        public async Task<IActionResult> Index(
            string? searchTerm,
            int? categoryId,
            int? stallId,
            bool availableOnly = false)
        {
            var categories = await _context.EquipmentCategories
                .AsNoTracking()
                .OrderBy(c => c.CategoryName)
                .ToListAsync();

            var stalls = await _context.Stalls
                .AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.StallName)
                .ToListAsync();

            var query = _context.Equipment
                .AsNoTracking()
                .Include(e => e.Stall)
                .Include(e => e.Category)
                .Where(e => e.IsActive && e.Stall.IsActive);

            if (categoryId.HasValue)
            {
                query = query.Where(e => e.CategoryId == categoryId.Value);
            }

            if (stallId.HasValue)
            {
                query = query.Where(e => e.StallId == stallId.Value);
            }

            if (availableOnly)
            {
                query = query.Where(e =>
                    e.AvailableQuantity > 0 &&
                    e.ConditionStatus != "Under Maintenance");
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

            var equipmentItems = await query
                .OrderByDescending(e => e.AvailableQuantity > 0 && e.ConditionStatus != "Under Maintenance")
                .ThenBy(e => e.EquipmentName)
                .Select(e => new CatalogEquipmentItemViewModel
                {
                    EquipmentId = e.EquipmentId,
                    EquipmentName = e.EquipmentName,
                    Description = e.Description,
                    CategoryName = e.Category.CategoryName,
                    StallName = e.Stall.StallName,
                    StallLocation = e.Stall.LocationDescription,
                    TotalQuantity = e.TotalQuantity,
                    AvailableQuantity = e.AvailableQuantity,
                    ConditionStatus = e.ConditionStatus ?? "Good"
                })
                .ToListAsync();

            var model = new StudentCatalogViewModel
            {
                SearchTerm = searchTerm,
                CategoryId = categoryId,
                StallId = stallId,
                AvailableOnly = availableOnly,
                Equipment = equipmentItems,
                Categories = categories,
                Stalls = stalls
            };

            return View(model);
        }

        // GET: /Rentals/Request/1
        [HttpGet]
        [ActionName("Request")]
        public async Task<IActionResult> RequestEquipment(int id)
        {
            var equipment = await _context.Equipment
                .AsNoTracking()
                .Include(e => e.Stall)
                .Include(e => e.Category)
                .FirstOrDefaultAsync(e =>
                    e.EquipmentId == id &&
                    e.IsActive &&
                    e.Stall.IsActive);

            if (equipment == null)
            {
                return NotFound();
            }

            if (!EquipmentAvailabilityHelper.IsAvailableForRental(
                equipment.AvailableQuantity,
                equipment.ConditionStatus,
                equipment.IsActive))
            {
                TempData["ErrorMessage"] =
                    $"'{equipment.EquipmentName}' is currently unavailable for rental.";
                return RedirectToAction(nameof(Index));
            }

            var model = new RentalRequestViewModel
            {
                Quantity = 1,
                ExpectedReturnDate = DateTime.Today.AddDays(1).AddHours(17)
            };

            PopulateEquipmentDisplayContext(model, equipment);
            return View(model);
        }

        // POST: /Rentals/Request
        [HttpPost]
        [ActionName("Request")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestEquipment(RentalRequestViewModel model)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var equipment = await _context.Equipment
                .AsNoTracking()
                .Include(e => e.Stall)
                .Include(e => e.Category)
                .FirstOrDefaultAsync(e =>
                    e.EquipmentId == model.EquipmentId &&
                    e.IsActive &&
                    e.Stall.IsActive);

            if (equipment == null)
            {
                TempData["ErrorMessage"] =
                    "The selected equipment is no longer available.";
                return RedirectToAction(nameof(Index));
            }

            PopulateEquipmentDisplayContext(model, equipment);

            if (!EquipmentAvailabilityHelper.IsAvailableForRental(
                equipment.AvailableQuantity,
                equipment.ConditionStatus,
                equipment.IsActive))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "This equipment is currently unavailable for rental.");
            }
            else if (model.Quantity > equipment.AvailableQuantity)
            {
                ModelState.AddModelError(
                    nameof(model.Quantity),
                    $"Requested quantity cannot exceed the currently available quantity ({equipment.AvailableQuantity}).");
            }

            if (model.ExpectedReturnDate <= DateTime.Now)
            {
                ModelState.AddModelError(
                    nameof(model.ExpectedReturnDate),
                    "Expected return date and time must be in the future.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var rental = new RentalTransaction
            {
                BorrowerId = userId,
                StallId = equipment.StallId,
                RequestDate = DateTime.UtcNow,
                ExpectedReturnDate = model.ExpectedReturnDate,
                Status = "Pending",
                Purpose = model.Purpose.Trim(),
                Remarks = string.IsNullOrWhiteSpace(model.Remarks)
                    ? null
                    : model.Remarks.Trim(),
                RentalDetails = new List<RentalDetail>
                {
                    new RentalDetail
                    {
                        EquipmentId = equipment.EquipmentId,
                        Quantity = model.Quantity
                    }
                },
                StatusHistory = new List<RentalStatusHistory>
                {
                    new RentalStatusHistory
                    {
                        ChangedByUserId = userId,
                        PreviousStatus = null,
                        NewStatus = "Pending",
                        ChangedAt = DateTime.UtcNow,
                        Notes = "Rental request submitted by student."
                    }
                }
            };

            _context.RentalTransactions.Add(rental);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                $"Rental request #{rental.RentalId} submitted successfully! Current status: Pending.";

            return RedirectToAction(nameof(Confirmation), new { id = rental.RentalId });
        }

        // GET: /Rentals/History - student's previous and ongoing transactions.
        [HttpGet]
        public async Task<IActionResult> History()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            var rentals = await _context.RentalTransactions
                .AsNoTracking()
                .Where(r => r.BorrowerId == userId)
                .Include(r => r.Stall)
                .Include(r => r.RentalDetails).ThenInclude(d => d.Equipment)
                .OrderByDescending(r => r.RequestDate)
                .ToListAsync();

            var model = new StudentRentalHistoryViewModel
            {
                Rentals = rentals.Select(r => new StudentRentalHistoryItemViewModel
                {
                    RentalId = r.RentalId,
                    EquipmentName = string.Join(", ", r.RentalDetails.Select(d => d.Equipment.EquipmentName)),
                    StallName = r.Stall.StallName,
                    Quantity = r.RentalDetails.Sum(d => d.Quantity),
                    Status = r.Status,
                    RequestDate = r.RequestDate,
                    ExpectedReturnDate = r.ExpectedReturnDate,
                    ReleasedAt = r.ReleasedAt,
                    ReturnedAt = r.ReturnedAt,
                    RejectionReason = r.RejectionReason
                }).ToList()
            };

            return View(model);
        }

        // GET: /Rentals/Confirmation/1
        [HttpGet]
        public async Task<IActionResult> Confirmation(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var rental = await _context.RentalTransactions
                .AsNoTracking()
                .Include(r => r.Stall)
                .Include(r => r.RentalDetails)
                    .ThenInclude(d => d.Equipment)
                .FirstOrDefaultAsync(r => r.RentalId == id && r.BorrowerId == userId);

            if (rental == null)
            {
                return NotFound();
            }

            return View(rental);
        }

        private static void PopulateEquipmentDisplayContext(
            RentalRequestViewModel model,
            Equipment equipment)
        {
            model.EquipmentId = equipment.EquipmentId;
            model.EquipmentName = equipment.EquipmentName;
            model.EquipmentDescription = equipment.Description;
            model.CategoryName = equipment.Category.CategoryName;
            model.StallName = equipment.Stall.StallName;
            model.StallLocation = equipment.Stall.LocationDescription;
            model.TotalQuantity = equipment.TotalQuantity;
            model.AvailableQuantity = equipment.AvailableQuantity;
            model.ConditionStatus = equipment.ConditionStatus ?? "Good";
        }
    }
}