
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace smart_corporate_cafeteria_management.ViewModels
{
    public class IngredientCalculatorViewModel
    {
        [Required(ErrorMessage = "Please select a recipe.")]
        public int? RecipeId { get; set; }

        [Required(ErrorMessage = "Please enter required servings.")]
        [Range(1, 10000, ErrorMessage = "Servings must be between 1 and 10000.")]
        public int RequiredServingSize { get; set; } = 1;

        public string RecipeName { get; set; } = string.Empty;

        public int OriginalServingSize { get; set; }

        public List<SelectListItem> AvailableRecipes { get; set; }
            = new List<SelectListItem>();

        public List<CalculatedIngredientViewModel> CalculatedIngredients
        { get; set; } = new List<CalculatedIngredientViewModel>();

        public bool HasCalculated { get; set; }

        // Nutrition analysis
        public NutritionSummaryViewModel WholeRecipeNutrition { get; set; }
            = new NutritionSummaryViewModel();

        public NutritionSummaryViewModel PerServingNutrition { get; set; }
            = new NutritionSummaryViewModel();

        public bool NutritionCalculationComplete { get; set; }

        public int NutritionAvailableIngredientCount { get; set; }

        public int NutritionUnavailableIngredientCount { get; set; }

        public string NutritionNotice { get; set; } = string.Empty;
    }

    public class CalculatedIngredientViewModel
    {
        public string IngredientName { get; set; } = string.Empty;

        public decimal OriginalQuantity { get; set; }

        public decimal RequiredQuantity { get; set; }

        public string Unit { get; set; } = string.Empty;

        public bool NutritionAvailable { get; set; }

        public string NutritionMessage { get; set; } = string.Empty;

        public NutritionSummaryViewModel Nutrition { get; set; }
            = new NutritionSummaryViewModel();
    }

    public class NutritionSummaryViewModel
    {
        public decimal Calories { get; set; }

        public decimal Protein { get; set; }

        public decimal Carbohydrates { get; set; }

        public decimal Fat { get; set; }

        public decimal Fiber { get; set; }

        public decimal Sugar { get; set; }

        public decimal Sodium { get; set; }
    }
}
