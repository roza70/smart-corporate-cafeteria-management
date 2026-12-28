using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace smart_corporate_cafeteria_management.Models
{
    public class ExpensePayment
    {
        [Key]
        public int ExpensePaymentId { get; set; }

        [Required]
        public int ExpenseId { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Range(typeof(decimal), "0.01", "9999999999999999.99")]
        public decimal Amount { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime PaymentDate { get; set; } = DateTime.Today;

        [StringLength(50)]
        public string? PaymentMethod { get; set; }

        [StringLength(100)]
        public string? Reference { get; set; }

        public int? PurchasePaymentId { get; set; }

        [Required]
        public string RecordedByUserId { get; set; } = string.Empty;

        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Expense? Expense { get; set; }

        public PurchasePayment? PurchasePayment { get; set; }

        public ApplicationUser? RecordedByUser { get; set; }
    }
}
