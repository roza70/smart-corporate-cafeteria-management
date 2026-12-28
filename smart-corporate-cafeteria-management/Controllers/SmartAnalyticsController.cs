using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Services;
using smart_corporate_cafeteria_management.ViewModels;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin")]
    public sealed class SmartAnalyticsController : Controller
    {
        private readonly CafeteriaDbContext _context;
        private readonly ISmartAnalyticsService _smartAnalyticsService;

        public SmartAnalyticsController(
            CafeteriaDbContext context,
            ISmartAnalyticsService smartAnalyticsService)
        {
            _context = context;
            _smartAnalyticsService = smartAnalyticsService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            DateTime? startDate,
            DateTime? endDate,
            CancellationToken cancellationToken)
        {
            DateTime today = DateTime.Today;
            DateTime currentMonthStart = new(today.Year, today.Month, 1);
            DateTime selectedStart = (startDate ?? currentMonthStart).Date;
            DateTime selectedEnd = (endDate ?? today).Date;

            bool invalidRange = selectedEnd < selectedStart ||
                                selectedEnd == DateTime.MaxValue.Date;
            if (invalidRange)
            {
                ModelState.AddModelError(
                    nameof(SmartAnalyticsOverviewViewModel.StartDate),
                    "Choose a valid date range with the end date on or after the start date. " +
                    "The current month is shown until the range is corrected.");
            }

            DateTime queryStart = invalidRange ? currentMonthStart : selectedStart;
            DateTime queryEnd = invalidRange ? today : selectedEnd;

            var analytics = await _smartAnalyticsService.GetSummaryAsync(
                queryStart,
                queryEnd,
                cancellationToken);

            int publishedMenus = await _context.DailyMenus
                .AsNoTracking()
                .CountAsync(menu =>
                    menu.IsPublished &&
                    menu.MenuDate >= queryStart &&
                    menu.MenuDate < queryEnd.AddDays(1),
                    cancellationToken);

            var viewModel = new SmartAnalyticsOverviewViewModel
            {
                StartDate = selectedStart,
                EndDate = selectedEnd,
                TotalEmployees = await _context.Employees
                    .AsNoTracking()
                    .CountAsync(cancellationToken),
                TotalDepartments = await _context.Departments
                    .AsNoTracking()
                    .CountAsync(cancellationToken),
                PublishedMenus = publishedMenus,
                Analytics = analytics
            };

            return View(viewModel);
        }
    }
}
