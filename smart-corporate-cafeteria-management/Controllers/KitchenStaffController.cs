
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Kitchen Staff")]
    public class KitchenStaffController : Controller
    {
        private readonly CafeteriaDbContext _context;

        public KitchenStaffController(CafeteriaDbContext context)
        {
            _context = context;
        }

        // Kitchen Dashboard
        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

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

            var totalRecipes = await _context.Recipes
                .AsNoTracking()
                .CountAsync();

            var todayCollections = await _context.MealCollections
                .AsNoTracking()
                .CountAsync(mc =>
                    mc.CollectionDate >= today &&
                    mc.CollectionDate < tomorrow);

            ViewBag.TodayMenu = todayMenu;
            ViewBag.TodayMenuItems = todayMenuItems;
            ViewBag.TodayMenuItemsCount = todayMenuItems.Count;
            ViewBag.TotalRecipes = totalRecipes;
            ViewBag.TodayCollections = todayCollections;
            ViewBag.MenuAvailable = todayMenu != null;

            return View();
        }

        // GET: KitchenStaff/PublishedMenus
        // Kitchen Staff can view published menus only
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
