
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.ViewModels;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Kitchen Staff")]
    public class IngredientPlanController : Controller
    {
        private readonly CafeteriaDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public IngredientPlanController(
            CafeteriaDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: IngredientPlan
        // Shows all saved ingredient plans.
        public async Task<IActionResult> Index()
        {
            var plans = await _context.IngredientPlans
                .AsNoTracking()
                .Include(p => p.CreatedByUser)
                .Include(p => p.Items)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return View(plans);
        }

        // GET: IngredientPlan/Details/5
        // Shows one saved plan with its ingredients.
        public async Task<IActionResult> Details(int id)
        {
            var plan = await _context.IngredientPlans
                .AsNoTracking()
                .Include(p => p.CreatedByUser)
                .Include(p => p.Items)
                .FirstOrDefaultAsync(p => p.IngredientPlanId == id);

            if (plan == null)
            {
                return NotFound();
            }

            return View(plan);
        }

        // GET: IngredientPlan/Create
        // Loads all active ingredients for selection.
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new IngredientPlanCreateViewModel();

            await LoadActiveIngredientsAsync(model);

            return View(model);
        }

        // POST: IngredientPlan/Create
        // Saves the selected ingredients and their quantities.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            IngredientPlanCreateViewModel model)
        {
            var selectedItems = model.Ingredients?
                .Where(i => i.IsSelected)
                .ToList()
                ?? new List<IngredientPlanIngredientViewModel>();

            // At least one ingredient must be selected.
            if (!selectedItems.Any())
            {
                ModelState.AddModelError(
                    nameof(model.Ingredients),
                    "Please select at least one ingredient.");
            }

            // Check for duplicate ingredient IDs.
            if (selectedItems
                .GroupBy(i => i.IngredientId)
                .Any(g => g.Count() > 1))
            {
                ModelState.AddModelError(
                    nameof(model.Ingredients),
                    "Duplicate ingredients are not allowed.");
            }

            // Every selected ingredient needs a valid quantity.
            foreach (var item in selectedItems)
            {
                if (!item.Quantity.HasValue ||
                    item.Quantity.Value <= 0 ||
                    item.Quantity.Value > 999999999999999.999m ||
                    decimal.Round(item.Quantity.Value, 3) != item.Quantity.Value)
                {
                    ModelState.AddModelError(
                        nameof(model.Ingredients),
                        "Enter a valid positive quantity with up to 3 decimal places for every selected ingredient.");
                    break;
                }
            }

            // Reload active ingredients from the database.
            // Posted ingredient names and units are not trusted.
            var selectedIds = selectedItems
                .Select(i => i.IngredientId)
                .Distinct()
                .ToList();

            var activeIngredients = await _context.Ingredients
                .Where(i => i.IsActive &&
                            selectedIds.Contains(i.IngredientId))
                .ToListAsync();

            // Make sure every selected ingredient still exists and is active.
            if (activeIngredients.Count != selectedIds.Count)
            {
                ModelState.AddModelError(
                    nameof(model.Ingredients),
                    "One or more selected ingredients are unavailable. Please refresh and try again.");
            }

            if (!ModelState.IsValid)
            {
                await LoadActiveIngredientsAsync(model);
                return View(model);
            }

            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
            {
                return Forbid();
            }

            // Create the main ingredient plan.
            var plan = new IngredientPlan
            {
                PlanName = model.PlanName.Trim(),
                Notes = string.IsNullOrWhiteSpace(model.Notes)
                    ? null
                    : model.Notes.Trim(),

                CreatedAt = DateTime.Now,
                CreatedByUserId = userId,

                Items = new List<IngredientPlanItem>()
            };

            // Save each selected ingredient with its quantity.
            foreach (var selected in selectedItems)
            {
                var ingredient = activeIngredients
                    .First(i => i.IngredientId == selected.IngredientId);

                plan.Items.Add(new IngredientPlanItem
                {
                    IngredientId = ingredient.IngredientId,

                    // Save snapshots to preserve historical information.
                    IngredientNameSnapshot = ingredient.IngredientName,
                    UnitSnapshot = ingredient.Unit,

                    Quantity = selected.Quantity!.Value
                });
            }

            _context.IngredientPlans.Add(plan);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Ingredient plan saved successfully!";

            return RedirectToAction(nameof(Details),
                new { id = plan.IngredientPlanId });
        }

        // Loads active ingredients from SQL Server.
        private async Task LoadActiveIngredientsAsync(
            IngredientPlanCreateViewModel model)
        {
            var activeIngredients = await _context.Ingredients
                .AsNoTracking()
                .Where(i => i.IsActive)
                .OrderBy(i => i.IngredientName)
                .ToListAsync();

            var selectedItems = model.Ingredients?
                .ToDictionary(i => i.IngredientId)
                ?? new Dictionary<int, IngredientPlanIngredientViewModel>();

            model.Ingredients = activeIngredients
                .Select(ingredient =>
                {
                    selectedItems.TryGetValue(
                        ingredient.IngredientId,
                        out var previous);

                    return new IngredientPlanIngredientViewModel
                    {
                        IngredientId = ingredient.IngredientId,
                        IngredientName = ingredient.IngredientName,
                        Unit = ingredient.Unit,

                        IsSelected = previous?.IsSelected ?? false,
                        Quantity = previous?.Quantity
                    };
                })
                .ToList();
        }
    }
}
