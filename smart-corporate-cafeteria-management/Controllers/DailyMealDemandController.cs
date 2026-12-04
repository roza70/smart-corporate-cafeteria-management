
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.ViewModels;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin")]
    public class DailyMealDemandController : Controller
    {
        private readonly CafeteriaDbContext _context;

        public DailyMealDemandController(CafeteriaDbContext context)
        {
            _context = context;
        }

        // GET: DailyMealDemand
        // Admin: View all daily demand plans
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var demands = await _context.DailyMealDemands
                .AsNoTracking()
                .OrderByDescending(d => d.DemandDate)
                .ToListAsync();

            return View(demands);
        }

        // POST: DailyMealDemand/Save
        // Admin: Create or update a demand plan
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(
            DateTime demandDate,
            int expectedMeals)
        {
            // Validate selected date
            if (demandDate == default)
            {
                TempData["Error"] =
                    "Please select a valid demand date.";

                return RedirectToAction(nameof(Index));
            }

            // Prevent meal planning for past dates
            // Today and future dates are allowed
            if (demandDate.Date < DateTime.Today)
            {
                TempData["Error"] =
                    "Meal planning is not allowed for past dates.";

                return RedirectToAction(nameof(Index));
            }

            // Validate expected meal quantity
            if (expectedMeals < 1)
            {
                TempData["Error"] =
                    "Expected meals must be at least 1.";

                return RedirectToAction(nameof(Index));
            }

            var date = demandDate.Date;

            // Check whether a plan already exists for this date
            var existingDemand = await _context.DailyMealDemands
                .FirstOrDefaultAsync(d => d.DemandDate == date);

            if (existingDemand != null)
            {
                // Update existing demand plan
                existingDemand.ExpectedMeals = expectedMeals;
                existingDemand.UpdatedAt = DateTime.Now;

                TempData["Success"] =
                    "Daily meal demand plan updated successfully!";
            }
            else
            {
                // Create a new demand plan
                var newDemand = new DailyMealDemand
                {
                    DemandDate = date,
                    ExpectedMeals = expectedMeals,
                    CreatedAt = DateTime.Now
                };

                _context.DailyMealDemands.Add(newDemand);

                TempData["Success"] =
                    "Daily meal demand plan created successfully!";
            }

            // Save changes to database
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] =
                    "Could not save the plan. A plan for this date may already exist. Please refresh and try again.";
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: DailyMealDemand/DailyReport
        // Admin: View one day's meal demand report
        [HttpGet]
        public async Task<IActionResult> DailyReport(DateTime? date)
        {
            var reportDate = date?.Date ?? DateTime.Today;

            var report = await BuildDemandReportAsync(
                reportDate,
                reportDate,
                "Daily Meal Demand Report"
            );

            return View("Report", report);
        }

        // GET: DailyMealDemand/WeeklyReport
        // Admin: View seven days' meal demand report
        [HttpGet]
        public async Task<IActionResult> WeeklyReport(DateTime? startDate)
        {
            var selectedDate = startDate?.Date ?? DateTime.Today;

            // Calculate Monday of the selected week
            var monday = selectedDate.AddDays(
                -(((int)selectedDate.DayOfWeek + 6) % 7)
            );

            var sunday = monday.AddDays(6);

            var report = await BuildDemandReportAsync(
                monday,
                sunday,
                "Weekly Meal Demand Report"
            );

            return View("Report", report);
        }

        // Common method for Daily and Weekly Reports
        private async Task<MealDemandReportViewModel>
            BuildDemandReportAsync(
                DateTime startDate,
                DateTime endDate,
                string title)
        {
            var exclusiveEndDate = endDate.Date.AddDays(1);

            // Get demand plans for the selected date range
            var demandPlans = await _context.DailyMealDemands
                .AsNoTracking()
                .Where(d =>
                    d.DemandDate >= startDate.Date &&
                    d.DemandDate < exclusiveEndDate)
                .ToListAsync();

            // Count only Approved meal collections
            var approvedCollections = await _context.MealCollections
                .AsNoTracking()
                .Where(m =>
                    m.Status == "Approved" &&
                    m.CollectionDate >= startDate.Date &&
                    m.CollectionDate < exclusiveEndDate)
                .Select(m => m.CollectionDate)
                .ToListAsync();

            // Expected meals grouped by date
            var expectedByDate = demandPlans.ToDictionary(
                d => d.DemandDate.Date,
                d => d.ExpectedMeals
            );

            // Actual approved collections grouped by date
            var actualByDate = approvedCollections
                .GroupBy(d => d.Date)
                .ToDictionary(
                    g => g.Key,
                    g => g.Count()
                );

            var report = new MealDemandReportViewModel
            {
                ReportTitle = title,
                StartDate = startDate.Date,
                EndDate = endDate.Date
            };

            // Generate one report row for every date
            for (var currentDate = startDate.Date;
                 currentDate <= endDate.Date;
                 currentDate = currentDate.AddDays(1))
            {
                expectedByDate.TryGetValue(
                    currentDate,
                    out var expected
                );

                actualByDate.TryGetValue(
                    currentDate,
                    out var actual
                );

                report.DailyReports.Add(
                    new DailyMealDemandReportRow
                    {
                        ReportDate = currentDate,
                        ExpectedMeals = expected,
                        ActualCollections = actual
                    }
                );
            }

            return report;
        }
    }
}
