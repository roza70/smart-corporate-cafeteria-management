using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize]
    public class EmployeeDashboardController : Controller
    {
        private readonly CafeteriaDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public EmployeeDashboardController(
            CafeteriaDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Employee Dashboard - Employee Only
        [Authorize(Roles = "Employee")]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || user.EmployeeId == null)
            {
                return Forbid();
            }

            var employeeId = user.EmployeeId.Value;

            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            // -----------------------------------------
            // EMPLOYEE INFORMATION
            // -----------------------------------------

            var employee = await _context.Employees
                .AsNoTracking()
                .Include(e => e.Department)
                .FirstOrDefaultAsync(e => e.EmployeeId == employeeId);

            if (employee == null)
            {
                return Forbid();
            }

            // -----------------------------------------
            // TODAY'S PUBLISHED MENU
            // -----------------------------------------

            var todayMenu = await _context.DailyMenus
                .AsNoTracking()
                .Include(m => m.DailyMenuItems)
                    .ThenInclude(mi => mi.FoodItem)
                        .ThenInclude(f => f!.FoodCategory)
                .Where(m =>
                    m.IsPublished &&
                    m.MenuDate >= today &&
                    m.MenuDate < tomorrow)
                .FirstOrDefaultAsync();

            var todayMenuItems = todayMenu?.DailyMenuItems
                .Where(mi =>
                    mi.FoodItem != null &&
                    mi.FoodItem.IsActive)
                .Select(mi => new
                {
                    CategoryName = mi.FoodItem!.FoodCategory != null
                        ? mi.FoodItem.FoodCategory.CategoryName
                        : "Uncategorized",

                    FoodName = mi.FoodItem!.FoodName
                })
                .ToList();

            // -----------------------------------------
            // TODAY'S MEAL COLLECTIONS
            // -----------------------------------------

            var todayCollections = await _context.MealCollections
                .AsNoTracking()
                .CountAsync(mc =>
                    mc.EmployeeID == employeeId &&
                    mc.CollectionDate >= today &&
                    mc.CollectionDate < tomorrow);

            // -----------------------------------------
            // EMPLOYEE MEAL COLLECTION HISTORY
            // -----------------------------------------

            var collectionHistory = await _context.MealCollections
                .AsNoTracking()
                .Where(mc => mc.EmployeeID == employeeId)
                .OrderByDescending(mc => mc.CollectionDate)
                .ThenByDescending(mc => mc.CollectionTime)
                .Take(10)
                .ToListAsync();

            // -----------------------------------------
            // EXISTING DASHBOARD DATA
            // -----------------------------------------

            ViewBag.Employee = employee;
            ViewBag.TodayMenuItems = todayMenuItems;
            ViewBag.TodayCollections = todayCollections;
            ViewBag.CollectionHistory = collectionHistory;
            ViewBag.MenuAvailable = todayMenu != null;

            // -----------------------------------------
            // YESTERDAY'S FOOD WASTE REPORT
            // -----------------------------------------

            var yesterday = today.AddDays(-1);

            // Retrieve yesterday's food waste records
            var yesterdayWaste = await _context.FoodWastes
                .AsNoTracking()
                .Where(f =>
                    f.WasteDate >= yesterday &&
                    f.WasteDate < today)
                .ToListAsync();

            // Calculate total prepared quantity
            var totalPrepared = yesterdayWaste.Sum(
                f => f.PreparedQuantityGrams);

            // Calculate total served quantity
            var totalServed = yesterdayWaste.Sum(
                f => f.ServedQuantityGrams);

            // Calculate edible surplus
            var edibleSurplus = yesterdayWaste.Sum(
                f => f.EdibleSurplusGrams);

            // Calculate unsafe waste
            var unsafeWaste = yesterdayWaste.Sum(
                f => f.UnsafeWasteGrams);

            // Calculate total waste
            var totalWaste = edibleSurplus + unsafeWaste;

            // -----------------------------------------
            // ESTIMATED PEOPLE FED CALCULATION
            // -----------------------------------------

            // Standard serving size: 500 grams
            const decimal servingSizeGrams = 500m;

            // Only edible surplus is used
            // Unsafe food is excluded
            var estimatedPeopleFed = (int)Math.Floor(
                edibleSurplus / servingSizeGrams);

            // -----------------------------------------
            // SEND FOOD WASTE DATA TO DASHBOARD VIEW
            // -----------------------------------------

            ViewBag.WasteDate = yesterday;

            ViewBag.YesterdayPreparedGrams = totalPrepared;

            ViewBag.YesterdayServedGrams = totalServed;

            ViewBag.YesterdayEdibleSurplusGrams = edibleSurplus;

            ViewBag.YesterdayUnsafeWasteGrams = unsafeWaste;

            ViewBag.YesterdayTotalWasteGrams = totalWaste;

            ViewBag.EstimatedPeopleFed = estimatedPeopleFed;

            ViewBag.ServingSizeGrams = servingSizeGrams;

            return View();
        }

        // Daily Food Menu - Admin and Employee
        [Authorize(Roles = "Admin,Employee")]
        public async Task<IActionResult> DailyFoodMenu()
        {
            var today = DateTime.Today;

            var publishedMenus = await _context.DailyMenus
                .AsNoTracking()
                .Include(m => m.DailyMenuItems)
                    .ThenInclude(mi => mi.FoodItem)
                        .ThenInclude(f => f!.FoodCategory)
                .Where(m =>
                    m.IsPublished &&
                    m.MenuDate < today.AddDays(1))
                .OrderByDescending(m => m.MenuDate)
                .ToListAsync();

            ViewBag.PublishedMenus = publishedMenus;

            return View();
        }
    }
}