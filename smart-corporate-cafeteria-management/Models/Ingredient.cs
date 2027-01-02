
using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.Models
{
    public class Ingredient
    {
        public int IngredientId { get; set; }

        [Required]
        [StringLength(150)]
        public string IngredientName { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string Unit { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        [StringLength(300)]
        public string? ImagePath { get; set; }

        public ICollection<RecipeIngredient> RecipeIngredients { get; set; }
            = new List<RecipeIngredient>();

        // One Ingredient can have multiple Nutrition Profiles
        public ICollection<IngredientNutrition> IngredientNutritions { get; set; }
            = new List<IngredientNutrition>();
    }
}
