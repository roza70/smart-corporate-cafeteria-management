using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace smart_corporate_cafeteria_management.Models
{
    public class Expense : IValidatableObject
    {
        [Key]
        public int ExpenseId { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public int ExpenseCategoryId { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Range(typeof(decimal), "0.01", "9999999999999999.99")]
        public decimal Amount { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime ExpenseDate { get; set; } = DateTime.Today;

        [StringLength(1000)]
        public string? Description { get; set; }

        public int? SupplierId { get; set; }

        [StringLength(500)]
        public string? ReceiptPath { get; set; }

        [Required]
        public string CreatedByUserId { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        [RegularExpression("^(Manual|GroceryPurchase)$")]
        public string SourceType { get; set; } = "Manual";

        public int? GroceryPurchaseId { get; set; }

        public bool IsVoided { get; set; }

        public DateTime? VoidedAt { get; set; }

        [StringLength(500)]
        public string? VoidReason { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public ExpenseCategory? ExpenseCategory { get; set; }

        public Supplier? Supplier { get; set; }

        public ApplicationUser? CreatedByUser { get; set; }

        public GroceryPurchase? GroceryPurchase { get; set; }

        public ICollection<ExpensePayment> Payments { get; set; } = new List<ExpensePayment>();

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Amount <= 0)
            {
                yield return new ValidationResult(
                    "Expense amount must be greater than zero.",
                    new[] { nameof(Amount) });
            }
            else if (decimal.Round(Amount, 2) != Amount)
            {
                yield return new ValidationResult(
                    "Expense amount cannot have more than two decimal places.",
                    new[] { nameof(Amount) });
            }

            if (SourceType == "Manual")
            {
                if (GroceryPurchaseId.HasValue)
                {
                    yield return new ValidationResult(
                        "Manual expenses cannot reference a grocery purchase.",
                        new[] { nameof(GroceryPurchaseId) });
                }
            }
            else if (SourceType == "GroceryPurchase")
            {
                if (!GroceryPurchaseId.HasValue)
                {
                    yield return new ValidationResult(
                        "A grocery purchase expense must reference a grocery purchase.",
                        new[] { nameof(GroceryPurchaseId) });
                }
            }
            else
            {
                yield return new ValidationResult(
                    "Expense source type must be Manual or GroceryPurchase.",
                    new[] { nameof(SourceType) });
            }

            if (IsVoided)
            {
                if (!VoidedAt.HasValue || string.IsNullOrWhiteSpace(VoidReason))
                {
                    yield return new ValidationResult(
                        "A voided expense requires a void timestamp and a non-empty reason.",
                        new[] { nameof(VoidedAt), nameof(VoidReason) });
                }
            }
            else if (VoidedAt.HasValue || VoidReason is not null)
            {
                yield return new ValidationResult(
                    "A non-voided expense cannot have void timestamp or reason values.",
                    new[] { nameof(VoidedAt), nameof(VoidReason) });
            }
        }
    }
}
