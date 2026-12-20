using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Procurement Staff")]
    public class ProcurementStaffController : Controller
    {
        private readonly CafeteriaDbContext _context;

        public ProcurementStaffController(CafeteriaDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // YESTERDAY'S FOOD WASTE INSIGHT

            var today = DateTime.Today;
            var yesterday = today.AddDays(-1);

            var yesterdayWaste = await _context.FoodWastes
                .AsNoTracking()
                .Where(f =>
                    f.WasteDate >= yesterday &&
                    f.WasteDate < today)
                .ToListAsync();

            // Calculate only safe edible surplus
            var edibleSurplus = yesterdayWaste
                .Sum(f => f.EdibleSurplusGrams);

            // Standard serving size
            const decimal servingSizeGrams = 500m;

            // Estimated people who could be fed
            var estimatedPeopleFed =
                (int)Math.Floor(edibleSurplus / servingSizeGrams);

            // Pass data to Dashboard View
            ViewBag.WasteDate = yesterday;
            ViewBag.YesterdayEdibleSurplusGrams = edibleSurplus;
            ViewBag.EstimatedPeopleFed = estimatedPeopleFed;
            ViewBag.ServingSizeGrams = servingSizeGrams;

            return View();
        }
    }
}