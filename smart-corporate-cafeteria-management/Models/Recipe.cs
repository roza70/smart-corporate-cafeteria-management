
using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.Models
{
    public class Recipe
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
        public string PreparationInstructions { get; set; }
            = string.Empty;

        [StringLength(300)]
        public string? ImagePath { get; set; }

        // One Recipe can contain multiple Ingredients
        public ICollection<RecipeIngredient> RecipeIngredients { get; set; }
            = new List<RecipeIngredient>();
    }
}
