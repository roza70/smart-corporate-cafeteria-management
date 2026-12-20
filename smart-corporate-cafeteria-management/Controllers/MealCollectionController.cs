
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using System.Data;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize]
    public class MealCollectionController : Controller
    {
        private readonly CafeteriaDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MealCollectionController(
            CafeteriaDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // =====================================
        // DISPLAY TODAY'S MEAL COLLECTION PAGE
        // ADMIN AND KITCHEN STAFF ONLY
        // =====================================

        [HttpGet]
        [Authorize(Roles = "Admin,Kitchen Staff")]
        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;

            var tokens = await _context.MealTokens
                .Include(t => t.Employee)
                .Where(t => t.TokenDate == today)
                .OrderBy(t => t.TokenNumber)
                .ToListAsync();

            ViewBag.Tokens = tokens;

            return View();
        }

        // =====================================
        // GENERATE DAILY UNIQUE TOKENS
        // ADMIN ONLY
        // =====================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GenerateDailyTokens()
        {
            var today = DateTime.Today;

            // Expire previous unused tokens
            var expiredTokens = await _context.MealTokens
                .Where(t =>
                    t.TokenDate < today &&
                    t.Status == "Active")
                .ToListAsync();

            foreach (var token in expiredTokens)
            {
                token.Status = "Expired";
            }

            // Get all employees
            var employees = await _context.Employees
                .OrderBy(e => e.EmployeeId)
                .ToListAsync();

            if (!employees.Any())
            {
                TempData["Message"] = "No employees found!";
                TempData["Status"] = "Rejected";

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            // Find employees who already have today's token
            var existingEmployeeIds = await _context.MealTokens
                .Where(t => t.TokenDate == today)
                .Select(t => t.EmployeeID)
                .ToListAsync();

            // Generate missing tokens
            var newTokens = new List<MealToken>();

            for (int i = 0; i < employees.Count; i++)
            {
                var employee = employees[i];

                if (existingEmployeeIds.Contains(employee.EmployeeId))
                {
                    continue;
                }

                string tokenNumber =
                    $"TK-{today:yyyyMMdd}-{employee.EmployeeId:D6}";

                var token = new MealToken
                {
                    EmployeeID = employee.EmployeeId,
                    TokenNumber = tokenNumber,
                    TokenDate = today,
                    Status = "Active",
                    GeneratedAt = DateTime.Now
                };

                newTokens.Add(token);
            }

            if (!newTokens.Any())
            {
                TempData["Message"] =
                    "Today's tokens have already been generated!";

                TempData["Status"] = "Approved";

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            _context.MealTokens.AddRange(newTokens);

            try
            {
                await _context.SaveChangesAsync();

                TempData["Message"] =
                    $"{newTokens.Count} daily tokens generated successfully!";

                TempData["Status"] = "Approved";
            }
            catch (DbUpdateException)
            {
                TempData["Message"] =
                    "Token generation failed. Please check for duplicate tokens and try again.";

                TempData["Status"] = "Rejected";
            }

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // PROCESS LUNCH COLLECTION USING TOKEN
        // ADMIN AND KITCHEN STAFF ONLY
        // =====================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Kitchen Staff")]
        public async Task<IActionResult> Collect(string tokenNumber)
        {
            if (string.IsNullOrWhiteSpace(tokenNumber))
            {
                TempData["Message"] = "Please enter a token number!";
                TempData["Status"] = "Rejected";

                return RedirectToAction(nameof(Index));
            }

            var today = DateTime.Today;

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                var token = await _context.MealTokens
                    .FirstOrDefaultAsync(t =>
                        t.TokenNumber == tokenNumber.Trim() &&
                        t.TokenDate == today &&
                        t.Status == "Active");

                if (token == null)
                {
                    await transaction.RollbackAsync();

                    TempData["Message"] =
                        "Invalid, expired or already used token!";

                    TempData["Status"] = "Rejected";

                    return RedirectToAction(nameof(Index));
                }

                var alreadyCollected = await _context.MealCollections
                    .AnyAsync(m =>
                        m.EmployeeID == token.EmployeeID &&
                        m.CollectionDate == today);

                if (alreadyCollected)
                {
                    await transaction.RollbackAsync();

                    TempData["Message"] =
                        "This employee has already collected lunch today!";

                    TempData["Status"] = "Rejected";

                    return RedirectToAction(nameof(Index));
                }

                token.Status = "Used";
                token.UsedAt = DateTime.Now;

                var collection = new MealCollection
                {
                    EmployeeID = token.EmployeeID,
                    CollectionDate = today,
                    CollectionTime = DateTime.Now.TimeOfDay,
                    Status = "Approved"
                };

                _context.MealCollections.Add(collection);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["Message"] =
                    $"Lunch collection successful! Token: {token.TokenNumber}";

                TempData["Status"] = "Approved";
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();

                TempData["Message"] =
                    "An error occurred while processing lunch collection.";

                TempData["Status"] = "Rejected";
            }

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // MEAL COLLECTION HISTORY
        // ADMIN / KITCHEN STAFF: ALL HISTORY
        // EMPLOYEE: OWN HISTORY ONLY
        // =====================================

        [HttpGet]
        [Authorize(Roles = "Admin,Kitchen Staff,Employee")]
        public async Task<IActionResult> History(
            DateTime? startDate,
            DateTime? endDate,
            string? search)
        {
            var query = _context.MealCollections
                .AsNoTracking()
                .Include(m => m.Employee)
                .AsQueryable();

            // Employee can see only their own history
            if (User.IsInRole("Employee"))
            {
                var currentUser =
                    await _userManager.GetUserAsync(User);

                if (currentUser?.EmployeeId == null)
                {
                    return Forbid();
                }

                int employeeId = currentUser.EmployeeId.Value;

                query = query.Where(m =>
                    m.EmployeeID == employeeId);
            }

            // Filter by starting date
            if (startDate.HasValue)
            {
                query = query.Where(m =>
                    m.CollectionDate >= startDate.Value.Date);
            }

            // Filter by ending date (inclusive)
            if (endDate.HasValue)
            {
                var exclusiveEndDate =
                    endDate.Value.Date.AddDays(1);

                query = query.Where(m =>
                    m.CollectionDate < exclusiveEndDate);
            }

            // Search by employee name or ID
            // Employee cannot search other employees
            if (!string.IsNullOrWhiteSpace(search) &&
                !User.IsInRole("Employee"))
            {
                search = search.Trim();

                query = query.Where(m =>
                    m.Employee != null &&
                    (m.Employee.EmployeeName.Contains(search) ||
                     m.Employee.EmployeeId.ToString().Contains(search)));
            }

            var history = await query
                .OrderByDescending(m => m.CollectionDate)
                .ThenByDescending(m => m.CollectionTime)
                .ToListAsync();

            // =====================================
            // EMPLOYEE FEEDBACK INTEGRATION
            // =====================================

            var collectionIds = history
                .Select(m => m.CollectionID)
                .ToList();

            var feedbackCollectionIds = await _context.EmployeeFeedbacks
                .Where(f => f.CollectionID.HasValue &&
                            collectionIds.Contains(f.CollectionID.Value))
                .Select(f => f.CollectionID!.Value)
                .ToListAsync();

            ViewBag.FeedbackCollectionIds = feedbackCollectionIds;

            ViewBag.StartDate =
                startDate?.ToString("yyyy-MM-dd");

            ViewBag.EndDate =
                endDate?.ToString("yyyy-MM-dd");

            ViewBag.Search =
                User.IsInRole("Employee") ? null : search;

            return View(history);
        }
    }
}
