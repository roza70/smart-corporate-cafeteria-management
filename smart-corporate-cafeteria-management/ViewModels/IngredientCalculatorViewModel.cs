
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
    }

    public class CalculatedIngredientViewModel
    {
        public string IngredientName { get; set; } = string.Empty;

        public decimal OriginalQuantity { get; set; }

        public decimal RequiredQuantity { get; set; }

        public string Unit { get; set; } = string.Empty;
    }
}
