
using smart_corporate_cafeteria_management.Models;

namespace smart_corporate_cafeteria_management.ViewModels
{
    // All Recipes Nutrition Overview
    public class RecipeNutritionAnalysisIndexViewModel
    {
        public List<RecipeNutritionSummaryViewModel> Recipes
        {
            get; set;
        } = new();

        public int TotalRecipes { get; set; }

        public int FullyAnalyzedRecipes { get; set; }

        public int PartiallyAnalyzedRecipes { get; set; }

        public int RecipesWithoutNutrition { get; set; }
    }

    // Individual Recipe Nutrition Summary
    public class RecipeNutritionSummaryViewModel
    {
        public int RecipeId { get; set; }

        public string RecipeName { get; set; } = string.Empty;

        public string? ImagePath { get; set; }

        public int ServingSize { get; set; }

        public int TotalIngredients { get; set; }

        public int AvailableIngredients { get; set; }

        public int UnavailableIngredients { get; set; }

        public decimal NutritionCoverage { get; set; }

        public bool NutritionCalculationComplete { get; set; }

        public NutritionSummaryViewModel TotalNutrition { get; set; }
            = new();
    }

    // Individual Recipe Nutrition Details
    public class RecipeNutritionAnalysisDetailsViewModel
    {
        public int RecipeId { get; set; }

        public string RecipeName { get; set; } = string.Empty;

        public string? Description { get; set; }

        public int OriginalServingSize { get; set; }

        public int TotalIngredients { get; set; }

        public int AvailableIngredients { get; set; }

        public int UnavailableIngredients { get; set; }

        public decimal NutritionCoverage { get; set; }

        public bool NutritionCalculationComplete { get; set; }

        public NutritionSummaryViewModel WholeRecipeNutrition { get; set; }
            = new();

        public NutritionSummaryViewModel PerServingNutrition { get; set; }
            = new();

        public List<RecipeNutritionIngredientViewModel> Ingredients
        {
            get; set;
        } = new();
    }

    // Ingredient-wise Nutrition Breakdown
    public class RecipeNutritionIngredientViewModel
    {
        public int IngredientId { get; set; }

        public string IngredientName { get; set; } = string.Empty;

        public decimal Quantity { get; set; }

        public string Unit { get; set; } = string.Empty;

        public string? ProfileName { get; set; }

        public bool NutritionAvailable { get; set; }

        public string NutritionMessage { get; set; } = string.Empty;

        public NutritionSummaryViewModel Nutrition { get; set; }
            = new();

        public string? DataSource { get; set; }

        public int? FdcId { get; set; }

        public string? NutritionBasis { get; set; }

        public bool ConversionIsApproximate { get; set; }
    }
}
