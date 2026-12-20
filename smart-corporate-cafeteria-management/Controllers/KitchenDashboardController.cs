
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Kitchen Staff")]
    public class KitchenDashboardController : Controller
    {
        private readonly CafeteriaDbContext _context;

        private const decimal ServingSizeGrams = 500m;

        public KitchenDashboardController(CafeteriaDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Yesterday's date range
            var yesterday = DateTime.Today.AddDays(-1);
            var today = DateTime.Today;

            // Retrieve yesterday's food waste records
            var yesterdayWaste = await _context.FoodWastes
                .AsNoTracking()
                .Where(f => f.WasteDate >= yesterday &&
                            f.WasteDate < today)
                .ToListAsync();

            // Calculate quantities
            var totalPrepared = yesterdayWaste.Sum(
                f => f.PreparedQuantityGrams);

            var totalServed = yesterdayWaste.Sum(
                f => f.ServedQuantityGrams);

            var edibleSurplus = yesterdayWaste.Sum(
                f => f.EdibleSurplusGrams);

            var unsafeWaste = yesterdayWaste.Sum(
                f => f.UnsafeWasteGrams);

            var totalWaste = edibleSurplus + unsafeWaste;

            // Only edible surplus is used for the people-fed estimate
            var estimatedPeopleFed = (int)Math.Floor(
                edibleSurplus / ServingSizeGrams);

            // Send data to Dashboard View
            ViewBag.WasteDate = yesterday;
            ViewBag.YesterdayPreparedGrams = totalPrepared;
            ViewBag.YesterdayServedGrams = totalServed;
            ViewBag.YesterdayEdibleSurplusGrams = edibleSurplus;
            ViewBag.YesterdayUnsafeWasteGrams = unsafeWaste;
            ViewBag.YesterdayTotalWasteGrams = totalWaste;
            ViewBag.EstimatedPeopleFed = estimatedPeopleFed;
            ViewBag.ServingSizeGrams = ServingSizeGrams;

            return View();
        }
    }
}
