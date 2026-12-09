using IskoRent.Constants;
using IskoRent.Data;
using IskoRent.Models;
using IskoRent.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoRent.Controllers
{
    [Authorize(Roles = AppRoles.StallPersonnel + "," + AppRoles.Admin)]
    public class RentalManagementController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public RentalManagementController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Staff see requests for their assigned stall; Admins can see all stalls.
        [HttpGet]
        public async Task<IActionResult> Index(string? status)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var isAdmin = await _userManager.IsInRoleAsync(user, AppRoles.Admin);
            if (!isAdmin && !user.StallId.HasValue)
            {
                TempData["ErrorMessage"] = "Your account is not assigned to a stall. Please contact an administrator.";
                return View(new RentalManagementViewModel());
            }

            var query = _context.RentalTransactions
                .AsNoTracking()
                .Include(r => r.Borrower)
                .Include(r => r.Stall)
                .Include(r => r.RentalDetails).ThenInclude(d => d.Equipment)
                .AsQueryable();

            if (!isAdmin) query = query.Where(r => r.StallId == user.StallId);
            if (!string.IsNullOrWhiteSpace(status)) query = query.Where(r => r.Status == status);

            var rentals = await query.OrderByDescending(r => r.RequestDate).ToListAsync();
            var model = new RentalManagementViewModel
            {
                StatusFilter = status,
                Rentals = rentals.Select(r => new RentalManagementItemViewModel
                {
                    RentalId = r.RentalId,
                    StudentName = r.Borrower.FullName,
                    StudentNumber = r.Borrower.StudentNumber,
                    StudentEmail = r.Borrower.Email,
                    StallName = r.Stall.StallName,
                    EquipmentName = string.Join(", ", r.RentalDetails.Select(d => d.Equipment.EquipmentName)),
                    Quantity = r.RentalDetails.Sum(d => d.Quantity),
                    Purpose = r.Purpose,
                    Status = r.Status,
                    RequestDate = r.RequestDate,
                    ExpectedReturnDate = r.ExpectedReturnDate,
                    ApprovedAt = r.ApprovedAt,
                    ReleasedAt = r.ReleasedAt,
                    ReturnedAt = r.ReturnedAt,
                    Remarks = r.Remarks,
                    RejectionReason = r.RejectionReason
                }).ToList()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var (rental, user) = await GetAuthorizedRentalAsync(id);
            if (rental == null || user == null) return NotFound();
            if (rental.Status != "Pending")
            {
                TempData["ErrorMessage"] = "Only pending rental requests can be approved.";
                return RedirectToAction(nameof(Index));
            }

            ChangeStatus(rental, user.Id, "Approved", "Rental request approved by stall personnel.");
            rental.ProcessedByUserId = user.Id;
            rental.ApprovedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Rental request #{id} approved.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string? rejectionReason)
        {
            var (rental, user) = await GetAuthorizedRentalAsync(id);
            if (rental == null || user == null) return NotFound();
            if (rental.Status != "Pending")
            {
                TempData["ErrorMessage"] = "Only pending rental requests can be rejected.";
                return RedirectToAction(nameof(Index));
            }
            if (string.IsNullOrWhiteSpace(rejectionReason) || rejectionReason.Trim().Length > 500)
            {
                TempData["ErrorMessage"] = "Please provide a rejection reason of no more than 500 characters.";
                return RedirectToAction(nameof(Index));
            }

            rental.RejectionReason = rejectionReason.Trim();
            rental.ProcessedByUserId = user.Id;
            ChangeStatus(rental, user.Id, "Rejected", rental.RejectionReason);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Rental request #{id} rejected.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Release(int id)
        {
            var (rental, user) = await GetAuthorizedRentalAsync(id);
            if (rental == null || user == null) return NotFound();
            if (rental.Status != "Approved")
            {
                TempData["ErrorMessage"] = "Only approved rentals can be released.";
                return RedirectToAction(nameof(Index));
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            foreach (var detail in rental.RentalDetails)
            {
                var equipment = await _context.Equipment.FirstOrDefaultAsync(e => e.EquipmentId == detail.EquipmentId);
                if (equipment == null || equipment.AvailableQuantity < detail.Quantity)
                {
                    TempData["ErrorMessage"] = "There is not enough available equipment to release this rental.";
                    return RedirectToAction(nameof(Index));
                }
                equipment.AvailableQuantity -= detail.Quantity;
                detail.ConditionAtRelease = equipment.ConditionStatus;
            }

            rental.ReleasedAt = DateTime.UtcNow;
            rental.ReleasedByUserId = user.Id;
            ChangeStatus(rental, user.Id, "Active", "Equipment released to the student.");
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["SuccessMessage"] = $"Equipment for rental #{id} marked as released.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Return(int id)
        {
            var (rental, user) = await GetAuthorizedRentalAsync(id);
            if (rental == null || user == null) return NotFound();
            if (rental.Status != "Active")
            {
                TempData["ErrorMessage"] = "Only active rentals can be marked as returned.";
                return RedirectToAction(nameof(Index));
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            foreach (var detail in rental.RentalDetails)
            {
                var equipment = await _context.Equipment.FirstOrDefaultAsync(e => e.EquipmentId == detail.EquipmentId);
                if (equipment == null) continue;
                equipment.AvailableQuantity = Math.Min(equipment.TotalQuantity, equipment.AvailableQuantity + detail.Quantity);
                detail.ConditionAtReturn = equipment.ConditionStatus;
            }

            rental.ReturnedAt = DateTime.UtcNow;
            rental.ReceivedByUserId = user.Id;
            ChangeStatus(rental, user.Id, "Returned", "Equipment returned and received by stall personnel.");
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["SuccessMessage"] = $"Rental #{id} marked as returned.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<(RentalTransaction? Rental, ApplicationUser? User)> GetAuthorizedRentalAsync(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return (null, null);
            var isAdmin = await _userManager.IsInRoleAsync(user, AppRoles.Admin);
            var query = _context.RentalTransactions
                .Include(r => r.RentalDetails)
                .ThenInclude(d => d.Equipment)
                .AsQueryable();
            if (!isAdmin) query = query.Where(r => r.StallId == user.StallId);
            var rental = await query.FirstOrDefaultAsync(r => r.RentalId == id);
            return (rental, user);
        }

        private void ChangeStatus(RentalTransaction rental, string userId, string newStatus, string notes)
        {
            _context.RentalStatusHistory.Add(new RentalStatusHistory
            {
                RentalId = rental.RentalId,
                ChangedByUserId = userId,
                PreviousStatus = rental.Status,
                NewStatus = newStatus,
                ChangedAt = DateTime.UtcNow,
                Notes = notes
            });
            rental.Status = newStatus;
        }
    }
}
