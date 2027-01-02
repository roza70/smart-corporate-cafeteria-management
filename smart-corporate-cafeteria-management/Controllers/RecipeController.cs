
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.Services;
using smart_corporate_cafeteria_management.ViewModels;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Kitchen Staff")]
    public class RecipeController : Controller
    {
        private readonly CafeteriaDbContext _context;
        private readonly IFoodImageStorageService _imageStorage;

        public RecipeController(
            CafeteriaDbContext context,
            IFoodImageStorageService imageStorage)
        {
            _context = context;
            _imageStorage = imageStorage;
        }

        // ============================================
        // RECIPE LIST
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
        // ============================================

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var recipe = await _context.Recipes
                .Include(r => r.RecipeIngredients)
                    .ThenInclude(ri => ri.Ingredient)
                .Include(r => r.RecipeIngredients)
                    .ThenInclude(ri => ri.IngredientNutrition)
                .FirstOrDefaultAsync(r => r.RecipeId == id);

            if (recipe == null)
                return NotFound();

            return View(recipe);
        }

        // ============================================
        // CREATE RECIPE
        // ADMIN ONLY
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
            var ingredients =
                await ValidateIngredientsAsync(viewModel);

            string? savedImagePath = null;

            if (ModelState.IsValid && viewModel.ImageFile != null && viewModel.ImageFile.Length > 0)
            {
                var saveResult = await _imageStorage.SaveImageAsync(
                    viewModel.ImageFile,
                    FoodImageFolder.Recipes);

                if (!saveResult.Succeeded)
                {
                    ModelState.AddModelError("ImageFile", saveResult.ErrorMessage ?? "Invalid image file.");
                }
                else
                {
                    savedImagePath = saveResult.RelativePath;
                }
            }

            if (!ModelState.IsValid)
            {
                if (savedImagePath != null)
                {
                    _imageStorage.TryDeleteImage(savedImagePath, FoodImageFolder.Recipes);
                }

                await LoadIngredientsAsync(viewModel);
                return View(viewModel);
            }

            var recipe = new Recipe
            {
                RecipeName = viewModel.RecipeName,
                Description = viewModel.Description,
                ServingSize = viewModel.ServingSize,

                PreparationTimeMinutes =
                    viewModel.PreparationTimeMinutes,

                CookingTimeMinutes =
                    viewModel.CookingTimeMinutes,

                PreparationInstructions =
                    viewModel.PreparationInstructions,

                ImagePath = savedImagePath
            };

            foreach (var item in viewModel.RecipeIngredients)
            {
                var ingredient = ingredients.First(
                    i => i.IngredientId == item.IngredientId);

                recipe.RecipeIngredients.Add(
                    new RecipeIngredient
                    {
                        IngredientId = ingredient.IngredientId,

                        IngredientNutritionId =
                            item.IngredientNutritionId,

                        Quantity = item.Quantity,

                        Unit = ingredient.Unit
                    });
            }

            try
            {
                _context.Recipes.Add(recipe);

                await _context.SaveChangesAsync();
            }
            catch
            {
                if (savedImagePath != null)
                {
                    _imageStorage.TryDeleteImage(savedImagePath, FoodImageFolder.Recipes);
                }

                throw;
            }

            TempData["SuccessMessage"] =
                "Recipe created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // ============================================
        // EDIT RECIPE
        // ADMIN ONLY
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

                PreparationTimeMinutes =
                    recipe.PreparationTimeMinutes,

                CookingTimeMinutes =
                    recipe.CookingTimeMinutes,

                PreparationInstructions =
                    recipe.PreparationInstructions,

                CurrentImagePath =
                    recipe.ImagePath,

                RecipeIngredients =
                    recipe.RecipeIngredients.Select(ri =>
                        new RecipeIngredientInputViewModel
                        {
                            IngredientId = ri.IngredientId,

                            IngredientNutritionId =
                                ri.IngredientNutritionId,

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

            var ingredients =
                await ValidateIngredientsAsync(viewModel);

            bool hasNewFile = viewModel.ImageFile != null && viewModel.ImageFile.Length > 0;
            if (hasNewFile && viewModel.RemoveImage)
            {
                ModelState.AddModelError(
                    "ImageFile",
                    "Please either upload a replacement image or select remove image, not both.");
            }

            // Authoritative existing path loaded strictly from DB entity.
            string? oldImagePath = recipe.ImagePath;
            string? newImagePath = null;

            if (ModelState.IsValid && hasNewFile)
            {
                var saveResult = await _imageStorage.SaveImageAsync(
                    viewModel.ImageFile!,
                    FoodImageFolder.Recipes);

                if (!saveResult.Succeeded)
                {
                    ModelState.AddModelError("ImageFile", saveResult.ErrorMessage ?? "Invalid image file.");
                }
                else
                {
                    newImagePath = saveResult.RelativePath;
                }
            }

            if (!ModelState.IsValid)
            {
                if (newImagePath != null)
                {
                    _imageStorage.TryDeleteImage(newImagePath, FoodImageFolder.Recipes);
                }

                viewModel.CurrentImagePath = oldImagePath;
                await LoadIngredientsAsync(viewModel);
                return View(viewModel);
            }

            recipe.RecipeName = viewModel.RecipeName;
            recipe.Description = viewModel.Description;
            recipe.ServingSize = viewModel.ServingSize;

            recipe.PreparationTimeMinutes =
                viewModel.PreparationTimeMinutes;

            recipe.CookingTimeMinutes =
                viewModel.CookingTimeMinutes;

            recipe.PreparationInstructions =
                viewModel.PreparationInstructions;

            if (newImagePath != null)
            {
                recipe.ImagePath = newImagePath;
            }
            else if (viewModel.RemoveImage)
            {
                recipe.ImagePath = null;
            }

            _context.RecipeIngredients.RemoveRange(
                recipe.RecipeIngredients);

            recipe.RecipeIngredients.Clear();

            foreach (var item in viewModel.RecipeIngredients)
            {
                var ingredient = ingredients.First(
                    i => i.IngredientId == item.IngredientId);

                recipe.RecipeIngredients.Add(
                    new RecipeIngredient
                    {
                        RecipeId = recipe.RecipeId,

                        IngredientId = ingredient.IngredientId,

                        IngredientNutritionId =
                            item.IngredientNutritionId,

                        Quantity = item.Quantity,

                        Unit = ingredient.Unit
                    });
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch
            {
                if (newImagePath != null)
                {
                    _imageStorage.TryDeleteImage(newImagePath, FoodImageFolder.Recipes);
                }

                throw;
            }

            if ((newImagePath != null || viewModel.RemoveImage) && !string.IsNullOrWhiteSpace(oldImagePath))
            {
                _imageStorage.TryDeleteImage(oldImagePath, FoodImageFolder.Recipes);
            }

            TempData["SuccessMessage"] =
                "Recipe updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // ============================================
        // LOAD NUTRITION PROFILES FOR AN INGREDIENT
        // AJAX ENDPOINT
        // ============================================

        [HttpGet]
        public async Task<IActionResult> GetNutritionProfiles(
            int ingredientId)
        {
            if (ingredientId <= 0)
                return BadRequest();

            var ingredientExists =
                await _context.Ingredients.AnyAsync(
                    i => i.IngredientId == ingredientId
                         && i.IsActive);

            if (!ingredientExists)
                return NotFound();

            var profiles = await _context.IngredientNutritions
                .Where(n => n.IngredientId == ingredientId)
                .OrderBy(n => n.ProfileName)
                .Select(n => new
                {
                    ingredientNutritionId =
                        n.IngredientNutritionId,

                    profileName = n.ProfileName,

                    nutritionUnit = n.NutritionUnit,

                    calories = n.Calories,

                    protein = n.Protein
                })
                .ToListAsync();

            return Json(profiles);
        }

        // ============================================
        // DELETE RECIPE
        // ADMIN ONLY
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

            string? oldImagePath = recipe.ImagePath;

            _context.Recipes.Remove(recipe);

            await _context.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(oldImagePath))
            {
                _imageStorage.TryDeleteImage(oldImagePath, FoodImageFolder.Recipes);
            }

            TempData["SuccessMessage"] =
                "Recipe deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        // ============================================
        // INGREDIENT CALCULATOR - GET
        // ============================================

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

        // ============================================
        // INGREDIENT CALCULATOR - POST
        // WITH NUTRITION ANALYSIS
        // ============================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Calculate(
            IngredientCalculatorViewModel viewModel)
        {
            if (!ModelState.IsValid)
            {
                await LoadRecipesForCalculatorAsync(viewModel);
                return View("Calculator", viewModel);
            }

            var recipe = await _context.Recipes
                .AsNoTracking()
                .Include(r => r.RecipeIngredients)
                    .ThenInclude(ri => ri.Ingredient)
                .Include(r => r.RecipeIngredients)
                    .ThenInclude(ri => ri.IngredientNutrition)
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

            if (recipe.ServingSize <= 0)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "The original recipe serving size is invalid.");

                await LoadRecipesForCalculatorAsync(viewModel);

                return View("Calculator", viewModel);
            }

            if (!recipe.RecipeIngredients.Any())
            {
                ModelState.AddModelError(
                    string.Empty,
                    "This recipe does not have any ingredients.");

                await LoadRecipesForCalculatorAsync(viewModel);

                return View("Calculator", viewModel);
            }

            viewModel.RecipeName = recipe.RecipeName;

            viewModel.OriginalServingSize = recipe.ServingSize;

            var wholeNutrition =
                new NutritionSummaryViewModel();

            viewModel.NutritionAvailableIngredientCount = 0;

            viewModel.NutritionUnavailableIngredientCount = 0;

            viewModel.CalculatedIngredients =
                new List<CalculatedIngredientViewModel>();

            foreach (var ri in recipe.RecipeIngredients)
            {
                // Scale ingredient quantity according to servings.
                var calculatedQuantity =
                    (ri.Quantity * viewModel.RequiredServingSize)
                    / recipe.ServingSize;

                var item = new CalculatedIngredientViewModel
                {
                    IngredientName =
                        ri.Ingredient?.IngredientName
                        ?? "Unknown Ingredient",

                    OriginalQuantity = ri.Quantity,

                    RequiredQuantity = calculatedQuantity,

                    Unit = ri.Unit
                };

                var profile = ri.IngredientNutrition;

                if (profile == null)
                {
                    item.NutritionAvailable = false;

                    item.NutritionMessage =
                        "No nutrition profile selected.";

                    viewModel.NutritionUnavailableIngredientCount++;

                    viewModel.CalculatedIngredients.Add(item);

                    continue;
                }

                // Convert ingredient quantity to nutrition basis.
                if (!TryGetNutritionFactor(
                    calculatedQuantity,
                    ri.Unit,
                    profile.NutritionBasis,
                    profile.NutritionUnit,
                    profile.DensityGPerMl,
                    out decimal factor,
                    out string conversionError))
                {
                    item.NutritionAvailable = false;

                    item.NutritionMessage = conversionError;

                    viewModel.NutritionUnavailableIngredientCount++;

                    viewModel.CalculatedIngredients.Add(item);

                    continue;
                }

                item.NutritionAvailable = true;

                item.NutritionMessage =
                    "Nutrition calculated.";

                item.Nutrition = new NutritionSummaryViewModel
                {
                    Calories = RoundNutrition(
                        Convert.ToDecimal(profile.Calories) * factor),

                    Protein = RoundNutrition(
                        Convert.ToDecimal(profile.Protein) * factor),

                    Carbohydrates = RoundNutrition(
                        Convert.ToDecimal(profile.Carbohydrates) * factor),

                    Fat = RoundNutrition(
                        Convert.ToDecimal(profile.Fat) * factor),

                    Fiber = RoundNutrition(
                        Convert.ToDecimal(profile.Fiber) * factor),

                    Sugar = RoundNutrition(
                        Convert.ToDecimal(profile.Sugar) * factor),

                    Sodium = RoundNutrition(
                        Convert.ToDecimal(profile.Sodium) * factor)
                };

                AddNutrition(wholeNutrition, item.Nutrition);

                viewModel.NutritionAvailableIngredientCount++;

                viewModel.CalculatedIngredients.Add(item);
            }

            // Whole recipe nutrition.
            viewModel.WholeRecipeNutrition = wholeNutrition;

            // Nutrition per requested serving.
            viewModel.PerServingNutrition = DivideNutrition(
                wholeNutrition,
                viewModel.RequiredServingSize);

            viewModel.NutritionCalculationComplete =
                viewModel.NutritionUnavailableIngredientCount == 0;

            if (viewModel.NutritionCalculationComplete)
            {
                viewModel.NutritionNotice =
                    "Nutrition analysis completed for all ingredients.";
            }
            else
            {
                viewModel.NutritionNotice =
                    "Nutrition analysis is partial. "
                    + viewModel.NutritionAvailableIngredientCount
                    + " ingredient(s) calculated; "
                    + viewModel.NutritionUnavailableIngredientCount
                    + " ingredient(s) could not be calculated. "
                    + "The totals include only ingredients with valid nutrition data.";
            }

            viewModel.HasCalculated = true;

            await LoadRecipesForCalculatorAsync(viewModel);

            return View("Calculator", viewModel);
        }

        // ============================================
        // NUTRITION CALCULATION HELPERS
        // ============================================

        private static decimal RoundNutrition(decimal value)
        {
            return Math.Round(
                value,
                2,
                MidpointRounding.AwayFromZero);
        }

        private static void AddNutrition(
            NutritionSummaryViewModel total,
            NutritionSummaryViewModel item)
        {
            total.Calories += item.Calories;
            total.Protein += item.Protein;
            total.Carbohydrates += item.Carbohydrates;
            total.Fat += item.Fat;
            total.Fiber += item.Fiber;
            total.Sugar += item.Sugar;
            total.Sodium += item.Sodium;

            total.Calories = RoundNutrition(total.Calories);
            total.Protein = RoundNutrition(total.Protein);
            total.Carbohydrates = RoundNutrition(total.Carbohydrates);
            total.Fat = RoundNutrition(total.Fat);
            total.Fiber = RoundNutrition(total.Fiber);
            total.Sugar = RoundNutrition(total.Sugar);
            total.Sodium = RoundNutrition(total.Sodium);
        }

        private static NutritionSummaryViewModel DivideNutrition(
            NutritionSummaryViewModel total,
            int servings)
        {
            if (servings <= 0)
                return new NutritionSummaryViewModel();

            return new NutritionSummaryViewModel
            {
                Calories = RoundNutrition(
                    total.Calories / servings),

                Protein = RoundNutrition(
                    total.Protein / servings),

                Carbohydrates = RoundNutrition(
                    total.Carbohydrates / servings),

                Fat = RoundNutrition(
                    total.Fat / servings),

                Fiber = RoundNutrition(
                    total.Fiber / servings),

                Sugar = RoundNutrition(
                    total.Sugar / servings),

                Sodium = RoundNutrition(
                    total.Sodium / servings)
            };
        }

        // ============================================
        // NUTRITION UNIT CONVERSION
        // ============================================

        private static bool TryGetNutritionFactor(
            decimal quantity,
            string ingredientUnit,
            string? nutritionBasis,
            string? nutritionUnit,
            decimal? densityGPerMl,
            out decimal factor,
            out string error)
        {
            factor = 0;

            error = string.Empty;

            string basis =
                !string.IsNullOrWhiteSpace(nutritionBasis)
                    ? nutritionBasis.Trim()
                    : nutritionUnit?.Trim() ?? string.Empty;

            var match = Regex.Match(
                basis,
                @"(?<amount>\d+(?:\.\d+)?)\s*(?<unit>kilograms?|kg|grams?|g|milliliters?|millilitres?|ml|liters?|litres?|l)\b",
                RegexOptions.IgnoreCase);

            if (!match.Success)
            {
                error = "Unsupported nutrition basis: " + basis;

                return false;
            }

            if (!decimal.TryParse(
                match.Groups["amount"].Value,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out decimal basisAmount)
                || basisAmount <= 0)
            {
                error = "Invalid nutrition basis amount.";

                return false;
            }

            string basisUnit = NormalizeNutritionUnit(
                match.Groups["unit"].Value);

            string sourceUnit = NormalizeNutritionUnit(
                ingredientUnit);

            if (basisUnit == "unknown"
                || sourceUnit == "unknown")
            {
                error = "Unsupported ingredient or nutrition unit.";

                return false;
            }

            decimal amountInBasisUnit;

            if (basisUnit == "g")
            {
                if (sourceUnit == "g")
                {
                    amountInBasisUnit = quantity;
                }
                else if (sourceUnit == "kg")
                {
                    amountInBasisUnit = quantity * 1000m;
                }
                else
                {
                    decimal density = densityGPerMl ?? 0m;

                    if (density <= 0)
                    {
                        error =
                            "Density is required to convert this ingredient into grams.";

                        return false;
                    }

                    decimal milliliters =
                        sourceUnit == "l"
                            ? quantity * 1000m
                            : quantity;

                    amountInBasisUnit =
                        milliliters * density;
                }
            }
            else if (basisUnit == "ml")
            {
                if (sourceUnit == "ml")
                {
                    amountInBasisUnit = quantity;
                }
                else if (sourceUnit == "l")
                {
                    amountInBasisUnit = quantity * 1000m;
                }
                else
                {
                    decimal density = densityGPerMl ?? 0m;

                    if (density <= 0)
                    {
                        error =
                            "Density is required to convert this ingredient into milliliters.";

                        return false;
                    }

                    decimal grams =
                        sourceUnit == "kg"
                            ? quantity * 1000m
                            : quantity;

                    amountInBasisUnit =
                        grams / density;
                }
            }
            else
            {
                error = "Unsupported nutrition basis unit.";

                return false;
            }

            factor = amountInBasisUnit / basisAmount;

            return true;
        }

        private static string NormalizeNutritionUnit(
            string? unit)
        {
            if (string.IsNullOrWhiteSpace(unit))
                return "unknown";

            string normalized = unit.Trim()
                .ToLowerInvariant()
                .Replace(" ", "");

            return normalized switch
            {
                "g" or "gram" or "grams" => "g",

                "kg" or "kilogram" or "kilograms" => "kg",

                "ml" or "milliliter" or "milliliters"
                    or "millilitre" or "millilitres" => "ml",

                "l" or "liter" or "liters"
                    or "litre" or "litres" => "l",

                _ => "unknown"
            };
        }

        // ============================================
        // LOAD CALCULATOR RECIPES
        // ============================================

        private async Task LoadRecipesForCalculatorAsync(
            IngredientCalculatorViewModel viewModel)
        {
            viewModel.AvailableRecipes =
                await _context.Recipes
                    .OrderBy(r => r.RecipeName)
                    .Select(r => new SelectListItem
                    {
                        Value = r.RecipeId.ToString(),

                        Text = r.RecipeName
                    })
                    .ToListAsync();
        }

        // ============================================
        // LOAD INGREDIENT DROPDOWN
        // ============================================

        private async Task LoadIngredientsAsync(
            RecipeFormViewModel viewModel)
        {
            viewModel.AvailableIngredients =
                await _context.Ingredients
                    .Where(i => i.IsActive)
                    .OrderBy(i => i.IngredientName)
                    .Select(i => new SelectListItem
                    {
                        Value = i.IngredientId.ToString(),

                        Text = i.IngredientName
                               + " (" + i.Unit + ")"
                    })
                    .ToListAsync();
        }

        // ============================================
        // VALIDATE INGREDIENTS AND NUTRITION PROFILES
        // ============================================

        private async Task<List<Ingredient>>
            ValidateIngredientsAsync(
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

            // Prevent duplicate ingredients in one recipe.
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
                    ingredientIds.Contains(i.IngredientId)
                    && i.IsActive)
                .ToListAsync();

            if (ingredients.Count != ingredientIds.Count)
            {
                ModelState.AddModelError(
                    "RecipeIngredients",
                    "One or more selected ingredients are invalid or inactive.");

                return ingredients;
            }

            // Validate each selected nutrition profile.
            foreach (var item in selectedItems)
            {
                var availableProfiles =
                    await _context.IngredientNutritions
                        .Where(n =>
                            n.IngredientId == item.IngredientId)
                        .Select(n => n.IngredientNutritionId)
                        .ToListAsync();

                if (availableProfiles.Any()
                    && item.IngredientNutritionId == null)
                {
                    ModelState.AddModelError(
                        "RecipeIngredients",
                        "Please select a Nutrition Profile for every ingredient that has available profiles.");

                    continue;
                }

                if (item.IngredientNutritionId.HasValue
                    && !availableProfiles.Contains(
                        item.IngredientNutritionId.Value))
                {
                    ModelState.AddModelError(
                        "RecipeIngredients",
                        "The selected Nutrition Profile does not belong to the selected ingredient.");
                }
            }

            return ingredients;
        }
    }
}
