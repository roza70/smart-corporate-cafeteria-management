
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.ViewModels;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Kitchen Staff")]
    public class FoodWasteController : Controller
    {
        private readonly CafeteriaDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public FoodWasteController(
            CafeteriaDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Display food waste history with date filtering and summary
        public async Task<IActionResult> Index(
            DateTime? startDate,
            DateTime? endDate)
        {
            var query = _context.FoodWastes
                .AsNoTracking()
                .Include(f => f.RecordedByUser)
                .AsQueryable();

            // Filter by starting date
            if (startDate.HasValue)
            {
                query = query.Where(f =>
                    f.WasteDate >= startDate.Value.Date);
            }

            // Filter by ending date
            if (endDate.HasValue)
            {
                var endExclusive =
                    endDate.Value.Date.AddDays(1);

                query = query.Where(f =>
                    f.WasteDate < endExclusive);
            }

            // Get filtered records
            var foodWastes = await query
                .OrderByDescending(f => f.WasteDate)
                .ThenByDescending(f => f.CreatedAt)
                .ToListAsync();

            // Create ViewModel and calculate summary
            var viewModel = new FoodWasteHistoryViewModel
            {
                StartDate = startDate,
                EndDate = endDate,

                FoodWastes = foodWastes,

                TotalPreparedGrams =
                    foodWastes.Sum(f =>
                        f.PreparedQuantityGrams),

                TotalServedGrams =
                    foodWastes.Sum(f =>
                        f.ServedQuantityGrams),

                TotalEdibleSurplusGrams =
                    foodWastes.Sum(f =>
                        f.EdibleSurplusGrams),

                TotalUnsafeWasteGrams =
                    foodWastes.Sum(f =>
                        f.UnsafeWasteGrams)
            };

            return View(viewModel);
        }

        // Display the create form
        [HttpGet]
        public IActionResult Create()
        {
            return View(new FoodWaste
            {
                WasteDate = DateTime.Today
            });
        }

        // Save a new food waste record
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("WasteDate,FoodName,PreparedQuantityGrams," +
                  "ServedQuantityGrams,EdibleSurplusGrams," +
                  "UnsafeWasteGrams,WasteReason,Notes")]
            FoodWaste foodWaste)
        {
            // Get the currently logged-in user
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
            {
                return Forbid();
            }

            // Set system-controlled properties
            foodWaste.RecordedByUserId = userId;
            foodWaste.CreatedAt = DateTime.Now;

            // This field is assigned by the server
            ModelState.Remove(
                nameof(FoodWaste.RecordedByUserId));

            // Calculate total accounted quantity
            decimal totalAccounted =
                foodWaste.ServedQuantityGrams +
                foodWaste.EdibleSurplusGrams +
                foodWaste.UnsafeWasteGrams;

            // Validate prepared quantity
            if (foodWaste.PreparedQuantityGrams <= 0)
            {
                ModelState.AddModelError(
                    nameof(foodWaste.PreparedQuantityGrams),
                    "Prepared quantity must be greater than zero.");
            }

            // Validate negative quantities
            if (foodWaste.ServedQuantityGrams < 0 ||
                foodWaste.EdibleSurplusGrams < 0 ||
                foodWaste.UnsafeWasteGrams < 0)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Quantities cannot be negative.");
            }

            // Accounted quantity cannot exceed prepared quantity
            if (totalAccounted > foodWaste.PreparedQuantityGrams)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Served, edible surplus and unsafe waste " +
                    "cannot exceed the prepared quantity.");
            }

            // Future date is not allowed
            if (foodWaste.WasteDate.Date > DateTime.Today)
            {
                ModelState.AddModelError(
                    nameof(foodWaste.WasteDate),
                    "Waste date cannot be in the future.");
            }

            // Return form if validation fails
            if (!ModelState.IsValid)
            {
                return View(foodWaste);
            }

            try
            {
                _context.FoodWastes.Add(foodWaste);

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Food waste record saved successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Unable to save the food waste record. " +
                    "Please try again.");

                return View(foodWaste);
            }
        }

        // Display one food waste record
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var foodWaste = await _context.FoodWastes
                .AsNoTracking()
                .Include(f => f.RecordedByUser)
                .FirstOrDefaultAsync(f =>
                    f.FoodWasteId == id);

            if (foodWaste == null)
            {
                return NotFound();
            }

            return View(foodWaste);
        }
    }
}
