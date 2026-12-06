using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace smart_corporate_cafeteria_management.Models
{
    public class InventoryBatch
    {
        [Key]
        public int InventoryBatchId { get; set; }

        [Required]
        public int InventoryItemId { get; set; }

        [StringLength(100)]
        public string? BatchNumber { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal ReceivedQuantity { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal RemainingQuantity { get; set; }

        public DateTime ReceivedDate { get; set; } = DateTime.Today;

        // Nullable because plates, glasses and equipment
        // usually do not have an expiry date.
        public DateTime? ExpiryDate { get; set; }

        // Supplier link for procurement integration
        public int? SupplierId { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }

        // Navigation Properties
        public InventoryItem? InventoryItem { get; set; }

        public Supplier? Supplier { get; set; }
    }
}