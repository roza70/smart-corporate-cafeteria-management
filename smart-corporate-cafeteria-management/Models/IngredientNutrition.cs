
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace smart_corporate_cafeteria_management.Models
{
    public class IngredientNutrition
    {
        public int IngredientNutritionId { get; set; }

        [Required]
        public int IngredientId { get; set; }

        [ForeignKey(nameof(IngredientId))]
        public Ingredient? Ingredient { get; set; }

        // Nutrition Profile Variation
        [Required]
        [StringLength(100)]
        public string ProfileName { get; set; } = "Default";

        [Range(0, 10000)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Calories { get; set; }

        [Range(0, 1000)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Protein { get; set; }

        [Range(0, 1000)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Carbohydrates { get; set; }

        [Range(0, 1000)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Fat { get; set; }

        [Range(0, 1000)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Fiber { get; set; }

        [Range(0, 1000)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Sugar { get; set; }

        [Range(0, 100000)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Sodium { get; set; }

        [Required]
        [StringLength(10)]
        public string NutritionUnit { get; set; } = "100g";

        // USDA FoodData Central Reference
        public int? FdcId { get; set; }

        [StringLength(30)]
        public string? UsdaDataType { get; set; }

        [StringLength(200)]
        public string? UsdaFoodDescription { get; set; }

        [StringLength(100)]
        public string? DataSource { get; set; }

        // Nutrition Conversion Reference
        [Required]
        [StringLength(10)]
        public string NutritionBasis { get; set; } = "100g";

        [Column(TypeName = "decimal(18,4)")]
        public decimal? DensityGPerMl { get; set; }

        [StringLength(150)]
        public string? ConversionSource { get; set; }

        public bool ConversionIsApproximate { get; set; } = false;

        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }
}
