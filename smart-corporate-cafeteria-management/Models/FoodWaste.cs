
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace smart_corporate_cafeteria_management.Models
{
    public class FoodWaste
    {
        [Key]
        public int FoodWasteId { get; set; }

        [Required]
        public DateTime WasteDate { get; set; } = DateTime.Today;

        [Required]
        [StringLength(100)]
        public string FoodName { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Range(0.01, 1000000)]
        public decimal PreparedQuantityGrams { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, 1000000)]
        public decimal ServedQuantityGrams { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, 1000000)]
        public decimal EdibleSurplusGrams { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, 1000000)]
        public decimal UnsafeWasteGrams { get; set; }

        [StringLength(300)]
        public string? WasteReason { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }

        [Required]
        public string RecordedByUserId { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey(nameof(RecordedByUserId))]
        public ApplicationUser? RecordedByUser { get; set; }
    }
}
