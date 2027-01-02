
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace smart_corporate_cafeteria_management.ViewModels
{
    public class RecipeFormViewModel
    {
        public int RecipeId { get; set; }

        [Required]
        [StringLength(150)]
        public string RecipeName { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        public string Description { get; set; } = string.Empty;

        [Range(1, 10000)]
        public int ServingSize { get; set; }

        [Range(0, 1440)]
        public int PreparationTimeMinutes { get; set; }

        [Range(0, 1440)]
        public int CookingTimeMinutes { get; set; }

        [Required]
        public string PreparationInstructions { get; set; } = string.Empty;

        // Display-only on GET; never bound or trusted on POST.
        [BindNever]
        public string? CurrentImagePath { get; set; }

        public IFormFile? ImageFile { get; set; }

        public bool RemoveImage { get; set; }

        public List<RecipeIngredientInputViewModel> RecipeIngredients { get; set; }
            = new List<RecipeIngredientInputViewModel>();

        public List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem>
            AvailableIngredients
        { get; set; }
            = new List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem>();
    }

    public class RecipeIngredientInputViewModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Please select an ingredient.")]
        public int IngredientId { get; set; }

        [Range(typeof(decimal), "0.001", "1000000",
            ErrorMessage = "Quantity must be greater than zero.")]
        public decimal Quantity { get; set; }

        public string Unit { get; set; } = string.Empty;

        // Selected USDA Nutrition Profile
        public int? IngredientNutritionId { get; set; }
    }
}
