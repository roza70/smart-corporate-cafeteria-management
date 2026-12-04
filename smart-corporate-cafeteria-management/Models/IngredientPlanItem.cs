
using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.Models
{
    public class IngredientPlanItem
    {
        public int IngredientPlanItemId { get; set; }

        [Required]
        public int IngredientPlanId { get; set; }

        public IngredientPlan? IngredientPlan { get; set; }

        [Required]
        public int IngredientId { get; set; }

        public Ingredient? Ingredient { get; set; }

        [Required]
        [StringLength(150)]
        public string IngredientNameSnapshot { get; set; }
            = string.Empty;

        [Required]
        [Range(typeof(decimal), "0.001", "999999999999999.999")]
        public decimal Quantity { get; set; }

        [Required]
        [StringLength(30)]
        public string UnitSnapshot { get; set; }
            = string.Empty;
    }
}
