using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace smart_corporate_cafeteria_management.Models
{
    public class InventoryItem
    {
        [Key]
        public int InventoryItemId { get; set; }

        [Required]
        [StringLength(150)]
        public string ItemName { get; set; } = string.Empty;

        [StringLength(100)]
        public string? ItemCode { get; set; }

        [Required]
        public int InventoryCategoryId { get; set; }

        [Required]
        [StringLength(30)]
        public string Unit { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal MinimumStockLevel { get; set; } = 0;

        [Column(TypeName = "decimal(18,2)")]
        public decimal ReorderLevel { get; set; } = 0;

        [StringLength(500)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        // Optional link to existing Ingredient table
        public int? IngredientId { get; set; }

        // Navigation Properties
        public InventoryCategory? InventoryCategory { get; set; }

        public Ingredient? Ingredient { get; set; }

        public ICollection<InventoryBatch> InventoryBatches { get; set; }
            = new List<InventoryBatch>();

        public ICollection<StockTransaction> StockTransactions { get; set; }
            = new List<StockTransaction>();
    }
}