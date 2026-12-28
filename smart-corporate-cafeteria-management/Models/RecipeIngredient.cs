
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace smart_corporate_cafeteria_management.Models
{
    public class RecipeIngredient
    {
        public int RecipeIngredientId { get; set; }

        [Required]
        public int RecipeId { get; set; }

        [ForeignKey(nameof(RecipeId))]
        public Recipe? Recipe { get; set; }

        [Required]
        public int IngredientId { get; set; }

        [ForeignKey(nameof(IngredientId))]
        public Ingredient? Ingredient { get; set; }

        // Selected Nutrition Profile
        // Nullable to preserve existing RecipeIngredient records.
        public int? IngredientNutritionId { get; set; }

        [ForeignKey(nameof(IngredientNutritionId))]
        public IngredientNutrition? IngredientNutrition { get; set; }

        [Range(typeof(decimal), "0.001", "1000000")]
        [Column(TypeName = "decimal(18,3)")]
        public decimal Quantity { get; set; }

        [Required]
        [StringLength(30)]
        public string Unit { get; set; } = string.Empty;
    }
}
