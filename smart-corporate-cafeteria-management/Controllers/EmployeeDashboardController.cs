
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

            var employee = await _context.Employees
                .AsNoTracking()
                .Include(e => e.Department)
                .FirstOrDefaultAsync(e => e.EmployeeId == employeeId);

            if (employee == null)
            {
                return Forbid();
            }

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

            var todayCollections = await _context.MealCollections
                .AsNoTracking()
                .CountAsync(mc =>
                    mc.EmployeeID == employeeId &&
                    mc.CollectionDate >= today &&
                    mc.CollectionDate < tomorrow);

            var collectionHistory = await _context.MealCollections
                .AsNoTracking()
                .Where(mc => mc.EmployeeID == employeeId)
                .OrderByDescending(mc => mc.CollectionDate)
                .ThenByDescending(mc => mc.CollectionTime)
                .Take(10)
                .ToListAsync();

            ViewBag.Employee = employee;
            ViewBag.TodayMenuItems = todayMenuItems;
            ViewBag.TodayCollections = todayCollections;
            ViewBag.CollectionHistory = collectionHistory;
            ViewBag.MenuAvailable = todayMenu != null;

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
