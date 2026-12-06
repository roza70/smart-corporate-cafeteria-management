
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Kitchen Staff")]
    public class IngredientController : Controller
    {
        private readonly CafeteriaDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        private static readonly string[] AllowedDesignations =
        {
            "Chef",
            "Kitchen Manager",
            "Cafeteria Manager"
        };

        public IngredientController(
            CafeteriaDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Checks Admin or approved Kitchen Staff designation.
        private async Task<bool> HasIngredientAccessAsync()
        {
            if (User.IsInRole("Admin"))
            {
                return true;
            }

            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.StaffID.HasValue)
            {
                return false;
            }

            var staffId = user.StaffID.Value;

            return await _context.Set<CafeteriaStaff>()
                .AsNoTracking()
                .AnyAsync(staff =>
                    staff.StaffID == staffId &&
                    staff.Status &&
                    staff.StaffRoleAssignments.Any(assignment =>
                        assignment.StaffRole != null &&
                        AllowedDesignations.Contains(
                            assignment.StaffRole.RoleName)));
        }

        // GET: Ingredient
        public async Task<IActionResult> Index()
        {
            if (!await HasIngredientAccessAsync())
            {
                return Forbid();
            }

            var ingredients = await _context.Ingredients
                .AsNoTracking()
                .OrderBy(i => i.IngredientName)
                .ToListAsync();

            return View(ingredients);
        }

        // GET: Ingredient/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            if (!await HasIngredientAccessAsync())
            {
                return Forbid();
            }

            return View();
        }

        // POST: Ingredient/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("IngredientName,Unit")] Ingredient ingredient)
        {
            if (!await HasIngredientAccessAsync())
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                return View(ingredient);
            }

            ingredient.IngredientName =
                ingredient.IngredientName.Trim();

            ingredient.Unit =
                ingredient.Unit.Trim();

            ingredient.IsActive = true;

            _context.Ingredients.Add(ingredient);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Ingredient added successfully!";

            return RedirectToAction(nameof(Index));
        }

        // GET: Ingredient/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            if (!await HasIngredientAccessAsync())
            {
                return Forbid();
            }

            var ingredient = await _context.Ingredients
                .FindAsync(id);

            if (ingredient == null)
            {
                return NotFound();
            }

            return View(ingredient);
        }

        // POST: Ingredient/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("IngredientName,Unit")] Ingredient updatedIngredient)
        {
            if (!await HasIngredientAccessAsync())
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                return View(updatedIngredient);
            }

            var ingredient = await _context.Ingredients
                .FindAsync(id);

            if (ingredient == null)
            {
                return NotFound();
            }

            ingredient.IngredientName =
                updatedIngredient.IngredientName.Trim();

            ingredient.Unit =
                updatedIngredient.Unit.Trim();

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Ingredient updated successfully!";

            return RedirectToAction(nameof(Index));
        }

        // POST: Ingredient/ToggleStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            if (!await HasIngredientAccessAsync())
            {
                return Forbid();
            }

            var ingredient = await _context.Ingredients
                .FindAsync(id);

            if (ingredient == null)
            {
                return NotFound();
            }

            ingredient.IsActive = !ingredient.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = ingredient.IsActive
                ? "Ingredient activated successfully!"
                : "Ingredient deactivated successfully!";

            return RedirectToAction(nameof(Index));
        }
    }
}
