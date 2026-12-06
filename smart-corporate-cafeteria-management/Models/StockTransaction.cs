using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace smart_corporate_cafeteria_management.Models
{
    public class StockTransaction
    {
        [Key]
        public int StockTransactionId { get; set; }

        [Required]
        public int InventoryItemId { get; set; }

        // Optional: transaction can be linked to a specific batch
        public int? InventoryBatchId { get; set; }

        [Required]
        [StringLength(30)]
        public string TransactionType { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal Quantity { get; set; }

        public DateTime TransactionDate { get; set; } = DateTime.Now;

        [StringLength(500)]
        public string? Notes { get; set; }

        // ASP.NET Identity user who performed the transaction
        public string? PerformedByUserId { get; set; }

        // Navigation Properties
        public InventoryItem? InventoryItem { get; set; }

        public InventoryBatch? InventoryBatch { get; set; }
    }
}