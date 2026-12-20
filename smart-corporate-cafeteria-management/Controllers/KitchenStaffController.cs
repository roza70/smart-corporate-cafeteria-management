using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using smart_corporate_cafeteria_management.Data;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Kitchen Staff")]
    public class KitchenStaffController : Controller
    {
        private readonly CafeteriaDbContext _context;

        private const decimal ServingSizeGrams = 500m;

        public KitchenStaffController(CafeteriaDbContext context)
        {
            _context = context;
        }

        // Kitchen Dashboard
        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            // -----------------------------------------
            // TODAY'S PUBLISHED MENU
            // -----------------------------------------

            var todayMenu = await _context.DailyMenus
                .AsNoTracking()
                .Include(m => m.DailyMenuItems)
                    .ThenInclude(mi => mi.FoodItem)
                .FirstOrDefaultAsync(m =>
                    m.MenuDate >= today &&
                    m.MenuDate < tomorrow &&
                    m.IsPublished);

            var todayMenuItems = todayMenu?.DailyMenuItems
                .Where(mi => mi.FoodItem != null)
                .Select(mi => mi.FoodItem!.FoodName)
                .ToList() ?? new List<string>();

            // -----------------------------------------
            // TOTAL RECIPES
            // -----------------------------------------

            var totalRecipes = await _context.Recipes
                .AsNoTracking()
                .CountAsync();

            // -----------------------------------------
            // TODAY'S APPROVED MEAL COLLECTIONS
            // -----------------------------------------

            var todayCollections = await _context.MealCollections
                .AsNoTracking()
                .CountAsync(mc =>
                    mc.CollectionDate >= today &&
                    mc.CollectionDate < tomorrow &&
                    mc.Status == "Approved");

            // -----------------------------------------
            // TODAY'S MEAL DEMAND PLAN
            // -----------------------------------------

            var todayDemand = await _context.DailyMealDemands
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.DemandDate == today);

            int expectedMeals = todayDemand?.ExpectedMeals ?? 0;

            int remainingMeals = Math.Max(
                expectedMeals - todayCollections, 0);

            int extraMeals = Math.Max(
                todayCollections - expectedMeals, 0);

            // -----------------------------------------
            // EXISTING DASHBOARD DATA
            // -----------------------------------------

            ViewBag.TodayMenu = todayMenu;
            ViewBag.TodayMenuItems = todayMenuItems;
            ViewBag.TodayMenuItemsCount = todayMenuItems.Count;
            ViewBag.TotalRecipes = totalRecipes;
            ViewBag.TodayCollections = todayCollections;
            ViewBag.MenuAvailable = todayMenu != null;

            ViewBag.DemandPlanAvailable = todayDemand != null;
            ViewBag.ExpectedMeals = expectedMeals;
            ViewBag.RemainingMeals = remainingMeals;
            ViewBag.ExtraMeals = extraMeals;

            // -----------------------------------------
            // KITCHEN TASK MANAGEMENT DASHBOARD DATA
            // -----------------------------------------

            var taskQuery = _context.KitchenTasks
                .AsNoTracking()
                .Include(t => t.AssignedToStaff)
                .AsQueryable();

            // Admin can view all kitchen tasks
            if (!User.IsInRole("Admin"))
            {
                var userId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

                if (string.IsNullOrEmpty(userId))
                    return Forbid();

                var currentUser = await _context.Users
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Id == userId);

                if (currentUser?.StaffID == null)
                    return Forbid();

                int staffId = currentUser.StaffID.Value;

                // Check active staff profile
                bool isActiveStaff = await _context.CafeteriaStaff
                    .AnyAsync(s =>
                        s.StaffID == staffId &&
                        s.Status);

                if (!isActiveStaff)
                    return Forbid();

                // Check Cafeteria Manager designation
                bool isManager = await _context.StaffRoleAssignments
                    .Join(
                        _context.StaffRoles,
                        assignment => assignment.RoleID,
                        role => role.RoleID,
                        (assignment, role) => new
                        {
                            assignment.StaffID,
                            role.RoleName
                        })
                    .AnyAsync(x =>
                        x.StaffID == staffId &&
                        x.RoleName == "Cafeteria Manager");

                // Non-managers can view their own tasks only
                if (!isManager)
                {
                    taskQuery = taskQuery.Where(t =>
                        t.AssignedToStaffID == staffId);
                }
            }

            // Get tasks visible to the current user
            var visibleTasks = await taskQuery
                .OrderByDescending(t => t.TaskDate)
                .ThenByDescending(t => t.CreatedAt)
                .ToListAsync();

            // Task Summary Counts
            ViewBag.TotalAssignedTasks = visibleTasks.Count;

            ViewBag.PendingTasks = visibleTasks.Count(t =>
                t.Status == "Pending");

            ViewBag.InProgressTasks = visibleTasks.Count(t =>
                t.Status == "In Progress");

            ViewBag.CompletedTasks = visibleTasks.Count(t =>
                t.Status == "Completed");

            // Today's Kitchen Tasks
            var todayKitchenTasks = visibleTasks
                .Where(t => t.TaskDate.Date == today)
                .OrderBy(t => t.Priority == "High" ? 0 :
                              t.Priority == "Medium" ? 1 : 2)
                .ToList();

            ViewBag.TodayKitchenTasks = todayKitchenTasks;

            // -----------------------------------------
            // YESTERDAY'S FOOD WASTE REPORT
            // -----------------------------------------

            var yesterday = today.AddDays(-1);

            var yesterdayWaste = await _context.FoodWastes
                .AsNoTracking()
                .Where(f =>
                    f.WasteDate >= yesterday &&
                    f.WasteDate < today)
                .ToListAsync();

            // Total prepared food
            var totalPrepared = yesterdayWaste.Sum(
                f => f.PreparedQuantityGrams);

            // Total served food
            var totalServed = yesterdayWaste.Sum(
                f => f.ServedQuantityGrams);

            // Edible surplus food
            var edibleSurplus = yesterdayWaste.Sum(
                f => f.EdibleSurplusGrams);

            // Unsafe food waste
            var unsafeWaste = yesterdayWaste.Sum(
                f => f.UnsafeWasteGrams);

            // Total food waste
            var totalWaste = edibleSurplus + unsafeWaste;

            // Only edible surplus is considered for donation
            // Unsafe food is never included in this calculation
            var estimatedPeopleFed = (int)Math.Floor(
                edibleSurplus / ServingSizeGrams);

            // Send Food Waste Report data to View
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

        // -----------------------------------------
        // PUBLISHED DAILY MENUS
        // -----------------------------------------

        [Authorize(Roles = "Admin,Kitchen Staff")]
        public async Task<IActionResult> PublishedMenus()
        {
            var publishedMenus = await _context.DailyMenus
                .AsNoTracking()
                .Where(m => m.IsPublished)
                .Include(m => m.DailyMenuItems)
                    .ThenInclude(mi => mi.FoodItem)
                .OrderByDescending(m => m.MenuDate)
                .ToListAsync();

            return View(publishedMenus);
        }
    }
}