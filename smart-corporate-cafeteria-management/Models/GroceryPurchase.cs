
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace smart_corporate_cafeteria_management.Models
{
    public class GroceryPurchase
    {
        [Key]
        public int PurchaseId { get; set; }

        [Required]
        [StringLength(50)]
        public string PurchaseNumber { get; set; } = string.Empty;

        [Required]
        public int SupplierId { get; set; }

        public DateTime PurchaseDate { get; set; } = DateTime.Today;

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }

        [Required]
        public string CreatedByUserId { get; set; } = string.Empty;

        // Navigation Properties
        public Supplier? Supplier { get; set; }

        public ApplicationUser? CreatedByUser { get; set; }

        public ICollection<GroceryPurchaseItem> PurchaseItems { get; set; }
            = new List<GroceryPurchaseItem>();
    }
}
