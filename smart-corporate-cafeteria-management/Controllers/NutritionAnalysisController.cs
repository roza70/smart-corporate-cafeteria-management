
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.ViewModels;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Kitchen Staff,Procurement Staff,Employee")]
    public class NutritionAnalysisController : Controller
    {
        private readonly CafeteriaDbContext _context;

        public NutritionAnalysisController(CafeteriaDbContext context)
        {
            _context = context;
        }

        // ============================================
        // ALL RECIPES NUTRITION OVERVIEW
        // ============================================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var recipes = await _context.Recipes
                .AsNoTracking()
                .Include(r => r.RecipeIngredients)
                    .ThenInclude(ri => ri.Ingredient)
                .Include(r => r.RecipeIngredients)
                    .ThenInclude(ri => ri.IngredientNutrition)
                .OrderBy(r => r.RecipeName)
                .ToListAsync();

            var viewModel = new RecipeNutritionAnalysisIndexViewModel();

            foreach (var recipe in recipes)
            {
                var summary = new RecipeNutritionSummaryViewModel
                {
                    RecipeId = recipe.RecipeId,
                    RecipeName = recipe.RecipeName,
                    ImagePath = recipe.ImagePath,
                    ServingSize = recipe.ServingSize,
                    TotalIngredients = recipe.RecipeIngredients.Count
                };

                var totalNutrition = new NutritionSummaryViewModel();

                foreach (var ri in recipe.RecipeIngredients)
                {
                    var profile = ri.IngredientNutrition;

                    if (profile == null)
                    {
                        summary.UnavailableIngredients++;
                        continue;
                    }

                    if (!TryGetNutritionFactor(
                        ri.Quantity,
                        ri.Unit,
                        profile.NutritionBasis,
                        profile.NutritionUnit,
                        profile.DensityGPerMl,
                        out decimal factor,
                        out _))
                    {
                        summary.UnavailableIngredients++;
                        continue;
                    }

                    var ingredientNutrition = CalculateNutrition(
                        profile, factor);

                    AddNutrition(totalNutrition, ingredientNutrition);

                    summary.AvailableIngredients++;
                }

                summary.TotalNutrition = totalNutrition;

                summary.NutritionCoverage =
                    summary.TotalIngredients == 0
                        ? 0
                        : Math.Round(
                            (decimal)summary.AvailableIngredients
                            / summary.TotalIngredients * 100m, 1);

                summary.NutritionCalculationComplete =
                    summary.TotalIngredients > 0
                    && summary.UnavailableIngredients == 0;

                viewModel.Recipes.Add(summary);
            }

            viewModel.TotalRecipes = viewModel.Recipes.Count;

            viewModel.FullyAnalyzedRecipes =
                viewModel.Recipes.Count(r =>
                    r.NutritionCalculationComplete);

            viewModel.PartiallyAnalyzedRecipes =
                viewModel.Recipes.Count(r =>
                    r.AvailableIngredients > 0
                    && r.UnavailableIngredients > 0);

            viewModel.RecipesWithoutNutrition =
                viewModel.Recipes.Count(r =>
                    r.AvailableIngredients == 0);

            return View(viewModel);
        }

        // ============================================
        // INDIVIDUAL RECIPE NUTRITION DETAILS
        // ============================================

        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var recipe = await _context.Recipes
                .AsNoTracking()
                .Include(r => r.RecipeIngredients)
                    .ThenInclude(ri => ri.Ingredient)
                .Include(r => r.RecipeIngredients)
                    .ThenInclude(ri => ri.IngredientNutrition)
                .FirstOrDefaultAsync(r => r.RecipeId == id);

            if (recipe == null)
                return NotFound();

            var viewModel = new RecipeNutritionAnalysisDetailsViewModel
            {
                RecipeId = recipe.RecipeId,
                RecipeName = recipe.RecipeName,
                Description = recipe.Description,
                OriginalServingSize = recipe.ServingSize,
                TotalIngredients = recipe.RecipeIngredients.Count
            };

            var wholeNutrition = new NutritionSummaryViewModel();

            foreach (var ri in recipe.RecipeIngredients)
            {
                var item = new RecipeNutritionIngredientViewModel
                {
                    IngredientId = ri.IngredientId,

                    IngredientName =
                        ri.Ingredient?.IngredientName
                        ?? "Unknown Ingredient",

                    Quantity = ri.Quantity,

                    Unit = ri.Unit
                };

                var profile = ri.IngredientNutrition;

                if (profile == null)
                {
                    item.NutritionAvailable = false;

                    item.NutritionMessage =
                        "No nutrition profile selected.";

                    viewModel.UnavailableIngredients++;

                    viewModel.Ingredients.Add(item);

                    continue;
                }

                item.ProfileName = profile.ProfileName;
                item.DataSource = profile.DataSource;
                item.FdcId = profile.FdcId;
                item.NutritionBasis = profile.NutritionBasis;
                item.ConversionIsApproximate =
                    profile.ConversionIsApproximate;

                if (!TryGetNutritionFactor(
                    ri.Quantity,
                    ri.Unit,
                    profile.NutritionBasis,
                    profile.NutritionUnit,
                    profile.DensityGPerMl,
                    out decimal factor,
                    out string conversionError))
                {
                    item.NutritionAvailable = false;

                    item.NutritionMessage = conversionError;

                    viewModel.UnavailableIngredients++;

                    viewModel.Ingredients.Add(item);

                    continue;
                }

                item.NutritionAvailable = true;

                item.NutritionMessage = "Nutrition calculated.";

                item.Nutrition = CalculateNutrition(profile, factor);

                AddNutrition(wholeNutrition, item.Nutrition);

                viewModel.AvailableIngredients++;

                viewModel.Ingredients.Add(item);
            }

            viewModel.WholeRecipeNutrition = wholeNutrition;

            viewModel.PerServingNutrition =
                DivideNutrition(
                    wholeNutrition,
                    recipe.ServingSize);

            viewModel.NutritionCoverage =
                viewModel.TotalIngredients == 0
                    ? 0
                    : Math.Round(
                        (decimal)viewModel.AvailableIngredients
                        / viewModel.TotalIngredients * 100m, 1);

            viewModel.NutritionCalculationComplete =
                viewModel.TotalIngredients > 0
                && viewModel.UnavailableIngredients == 0;

            return View(viewModel);
        }

        // ============================================
        // CALCULATE NUTRITION FROM PROFILE
        // ============================================

        private static NutritionSummaryViewModel CalculateNutrition(
            IngredientNutrition profile,
            decimal factor)
        {
            return new NutritionSummaryViewModel
            {
                Calories = RoundNutrition(
                    profile.Calories * factor),

                Protein = RoundNutrition(
                    profile.Protein * factor),

                Carbohydrates = RoundNutrition(
                    profile.Carbohydrates * factor),

                Fat = RoundNutrition(
                    profile.Fat * factor),

                Fiber = RoundNutrition(
                    profile.Fiber * factor),

                Sugar = RoundNutrition(
                    profile.Sugar * factor),

                Sodium = RoundNutrition(
                    profile.Sodium * factor)
            };
        }

        // ============================================
        // NUTRITION HELPERS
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
            total.Calories = RoundNutrition(
                total.Calories + item.Calories);

            total.Protein = RoundNutrition(
                total.Protein + item.Protein);

            total.Carbohydrates = RoundNutrition(
                total.Carbohydrates + item.Carbohydrates);

            total.Fat = RoundNutrition(
                total.Fat + item.Fat);

            total.Fiber = RoundNutrition(
                total.Fiber + item.Fiber);

            total.Sugar = RoundNutrition(
                total.Sugar + item.Sugar);

            total.Sodium = RoundNutrition(
                total.Sodium + item.Sodium);
        }

        private static NutritionSummaryViewModel DivideNutrition(
            NutritionSummaryViewModel total,
            int servings)
        {
            if (servings <= 0)
                return new NutritionSummaryViewModel();

            return new NutritionSummaryViewModel
            {
                Calories = RoundNutrition(total.Calories / servings),
                Protein = RoundNutrition(total.Protein / servings),
                Carbohydrates = RoundNutrition(total.Carbohydrates / servings),
                Fat = RoundNutrition(total.Fat / servings),
                Fiber = RoundNutrition(total.Fiber / servings),
                Sugar = RoundNutrition(total.Sugar / servings),
                Sodium = RoundNutrition(total.Sodium / servings)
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

            string basisUnit =
                NormalizeNutritionUnit(match.Groups["unit"].Value);

            string sourceUnit =
                NormalizeNutritionUnit(ingredientUnit);

            if (basisUnit == "unknown" || sourceUnit == "unknown")
            {
                error = "Unsupported ingredient or nutrition unit.";
                return false;
            }

            decimal amountInBasisUnit;

            if (basisUnit == "g")
            {
                if (sourceUnit == "g")
                    amountInBasisUnit = quantity;
                else if (sourceUnit == "kg")
                    amountInBasisUnit = quantity * 1000m;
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

                    amountInBasisUnit = milliliters * density;
                }
            }
            else if (basisUnit == "ml")
            {
                if (sourceUnit == "ml")
                    amountInBasisUnit = quantity;
                else if (sourceUnit == "l")
                    amountInBasisUnit = quantity * 1000m;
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

                    amountInBasisUnit = grams / density;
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

        private static string NormalizeNutritionUnit(string? unit)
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
    }
}
