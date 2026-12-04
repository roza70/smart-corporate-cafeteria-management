
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.ViewModels;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Kitchen Staff")]
    public class RecipeController : Controller
    {
        private readonly CafeteriaDbContext _context;

        public RecipeController(CafeteriaDbContext context)
        {
            _context = context;
        }

        // ============================================
        // RECIPE LIST
        // Admin and Kitchen Staff
        // ============================================

        public async Task<IActionResult> Index()
        {
            var recipes = await _context.Recipes
                .OrderBy(r => r.RecipeName)
                .ToListAsync();

            return View(recipes);
        }

        // ============================================
        // RECIPE DETAILS
        // Admin and Kitchen Staff
        // ============================================

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var recipe = await _context.Recipes
                .Include(r => r.RecipeIngredients)
                    .ThenInclude(ri => ri.Ingredient)
                .FirstOrDefaultAsync(r => r.RecipeId == id);

            if (recipe == null)
                return NotFound();

            return View(recipe);
        }

        // ============================================
        // CREATE RECIPE
        // Admin Only
        // ============================================

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            var viewModel = new RecipeFormViewModel();

            viewModel.RecipeIngredients.Add(
                new RecipeIngredientInputViewModel());

            await LoadIngredientsAsync(viewModel);

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(
            RecipeFormViewModel viewModel)
        {
            var ingredients = await ValidateIngredientsAsync(viewModel);

            if (!ModelState.IsValid)
            {
                await LoadIngredientsAsync(viewModel);
                return View(viewModel);
            }

            var recipe = new Recipe
            {
                RecipeName = viewModel.RecipeName,
                Description = viewModel.Description,
                ServingSize = viewModel.ServingSize,
                PreparationTimeMinutes = viewModel.PreparationTimeMinutes,
                CookingTimeMinutes = viewModel.CookingTimeMinutes,
                PreparationInstructions = viewModel.PreparationInstructions
            };

            foreach (var item in viewModel.RecipeIngredients)
            {
                var ingredient = ingredients.First(
                    i => i.IngredientId == item.IngredientId);

                recipe.RecipeIngredients.Add(new RecipeIngredient
                {
                    IngredientId = ingredient.IngredientId,
                    Quantity = item.Quantity,
                    Unit = ingredient.Unit
                });
            }

            _context.Recipes.Add(recipe);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Recipe created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // ============================================
        // EDIT RECIPE
        // Admin Only
        // ============================================

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var recipe = await _context.Recipes
                .Include(r => r.RecipeIngredients)
                    .ThenInclude(ri => ri.Ingredient)
                .FirstOrDefaultAsync(r => r.RecipeId == id);

            if (recipe == null)
                return NotFound();

            var viewModel = new RecipeFormViewModel
            {
                RecipeId = recipe.RecipeId,
                RecipeName = recipe.RecipeName,
                Description = recipe.Description,
                ServingSize = recipe.ServingSize,
                PreparationTimeMinutes = recipe.PreparationTimeMinutes,
                CookingTimeMinutes = recipe.CookingTimeMinutes,
                PreparationInstructions = recipe.PreparationInstructions,

                RecipeIngredients = recipe.RecipeIngredients.Select(ri =>
                    new RecipeIngredientInputViewModel
                    {
                        IngredientId = ri.IngredientId,
                        Quantity = ri.Quantity,
                        Unit = ri.Unit
                    }).ToList()
            };

            await LoadIngredientsAsync(viewModel);

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(
            int id,
            RecipeFormViewModel viewModel)
        {
            if (id != viewModel.RecipeId)
                return NotFound();

            var recipe = await _context.Recipes
                .Include(r => r.RecipeIngredients)
                .FirstOrDefaultAsync(r => r.RecipeId == id);

            if (recipe == null)
                return NotFound();

            var ingredients = await ValidateIngredientsAsync(viewModel);

            if (!ModelState.IsValid)
            {
                await LoadIngredientsAsync(viewModel);
                return View(viewModel);
            }

            recipe.RecipeName = viewModel.RecipeName;
            recipe.Description = viewModel.Description;
            recipe.ServingSize = viewModel.ServingSize;
            recipe.PreparationTimeMinutes = viewModel.PreparationTimeMinutes;
            recipe.CookingTimeMinutes = viewModel.CookingTimeMinutes;
            recipe.PreparationInstructions = viewModel.PreparationInstructions;

            _context.RecipeIngredients.RemoveRange(
                recipe.RecipeIngredients);

            recipe.RecipeIngredients.Clear();

            foreach (var item in viewModel.RecipeIngredients)
            {
                var ingredient = ingredients.First(
                    i => i.IngredientId == item.IngredientId);

                recipe.RecipeIngredients.Add(new RecipeIngredient
                {
                    RecipeId = recipe.RecipeId,
                    IngredientId = ingredient.IngredientId,
                    Quantity = item.Quantity,
                    Unit = ingredient.Unit
                });
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Recipe updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // ============================================
        // DELETE RECIPE
        // Admin Only
        // ============================================

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var recipe = await _context.Recipes
                .FirstOrDefaultAsync(r => r.RecipeId == id);

            if (recipe == null)
                return NotFound();

            return View(recipe);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var recipe = await _context.Recipes
                .FirstOrDefaultAsync(r => r.RecipeId == id);

            if (recipe == null)
                return NotFound();

            _context.Recipes.Remove(recipe);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Recipe deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        // ============================================
        // INGREDIENT CALCULATOR
        // Admin and Kitchen Staff
        // ============================================

        // Open Calculator

        [HttpGet]
        public async Task<IActionResult> Calculator()
        {
            var viewModel = new IngredientCalculatorViewModel
            {
                RequiredServingSize = 1
            };

            await LoadRecipesForCalculatorAsync(viewModel);

            return View(viewModel);
        }

        // Calculate Required Ingredients

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Calculate(
            IngredientCalculatorViewModel viewModel)
        {
            // Validate submitted data

            if (!ModelState.IsValid)
            {
                await LoadRecipesForCalculatorAsync(viewModel);

                return View("Calculator", viewModel);
            }

            // Fetch selected recipe and ingredients

            var recipe = await _context.Recipes
                .AsNoTracking()
                .Include(r => r.RecipeIngredients)
                    .ThenInclude(ri => ri.Ingredient)
                .FirstOrDefaultAsync(
                    r => r.RecipeId == viewModel.RecipeId);

            if (recipe == null)
            {
                ModelState.AddModelError(
                    nameof(viewModel.RecipeId),
                    "The selected recipe could not be found.");

                await LoadRecipesForCalculatorAsync(viewModel);

                return View("Calculator", viewModel);
            }

            // Validate original serving size

            if (recipe.ServingSize <= 0)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "The original recipe serving size is invalid.");

                await LoadRecipesForCalculatorAsync(viewModel);

                return View("Calculator", viewModel);
            }

            // Validate recipe ingredients

            if (recipe.RecipeIngredients == null ||
                !recipe.RecipeIngredients.Any())
            {
                ModelState.AddModelError(
                    string.Empty,
                    "This recipe does not have any ingredients.");

                await LoadRecipesForCalculatorAsync(viewModel);

                return View("Calculator", viewModel);
            }

            // Prepare calculation information

            viewModel.RecipeName = recipe.RecipeName;

            viewModel.OriginalServingSize = recipe.ServingSize;

            // Calculate ingredient quantities
            // Original recipe quantities remain unchanged.

            viewModel.CalculatedIngredients =
                recipe.RecipeIngredients.Select(ri =>
                    new CalculatedIngredientViewModel
                    {
                        IngredientName =
                            ri.Ingredient?.IngredientName
                            ?? "Unknown Ingredient",

                        OriginalQuantity = ri.Quantity,

                        RequiredQuantity =
                            (ri.Quantity * viewModel.RequiredServingSize)
                            / recipe.ServingSize,

                        Unit = ri.Unit
                    }).ToList();

            // Mark calculation as completed

            viewModel.HasCalculated = true;

            // Reload recipe dropdown

            await LoadRecipesForCalculatorAsync(viewModel);

            return View("Calculator", viewModel);
        }

        // ============================================
        // CALCULATOR RECIPE DROPDOWN
        // ============================================

        private async Task LoadRecipesForCalculatorAsync(
            IngredientCalculatorViewModel viewModel)
        {
            viewModel.AvailableRecipes = await _context.Recipes
                .AsNoTracking()
                .OrderBy(r => r.RecipeName)
                .Select(r => new SelectListItem
                {
                    Value = r.RecipeId.ToString(),
                    Text = r.RecipeName
                })
                .ToListAsync();
        }

        // ============================================
        // EXISTING INGREDIENT HELPERS
        // ============================================

        // Load Ingredient Dropdown

        private async Task LoadIngredientsAsync(
            RecipeFormViewModel viewModel)
        {
            viewModel.AvailableIngredients = await _context.Ingredients
                .Where(i => i.IsActive)
                .OrderBy(i => i.IngredientName)
                .Select(i => new SelectListItem
                {
                    Value = i.IngredientId.ToString(),
                    Text = i.IngredientName + " (" + i.Unit + ")"
                })
                .ToListAsync();
        }

        // Validate Selected Ingredients

        private async Task<List<Ingredient>> ValidateIngredientsAsync(
            RecipeFormViewModel viewModel)
        {
            var selectedItems = viewModel.RecipeIngredients;

            if (selectedItems == null || !selectedItems.Any())
            {
                ModelState.AddModelError(
                    "RecipeIngredients",
                    "At least one ingredient is required.");

                return new List<Ingredient>();
            }

            // Prevent duplicate ingredients

            if (selectedItems
                .GroupBy(x => x.IngredientId)
                .Any(g => g.Count() > 1))
            {
                ModelState.AddModelError(
                    "RecipeIngredients",
                    "The same ingredient cannot be added more than once.");

                return new List<Ingredient>();
            }

            var ingredientIds = selectedItems
                .Select(x => x.IngredientId)
                .ToList();

            var ingredients = await _context.Ingredients
                .Where(i =>
                    ingredientIds.Contains(i.IngredientId) &&
                    i.IsActive)
                .ToListAsync();

            if (ingredients.Count != ingredientIds.Count)
            {
                ModelState.AddModelError(
                    "RecipeIngredients",
                    "One or more selected ingredients are invalid or inactive.");
            }

            return ingredients;
        }
    }
}
