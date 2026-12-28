using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace smart_corporate_cafeteria_management.Models
{
    public class Budget : IValidatableObject
    {
        [Key]
        public int BudgetId { get; set; }

        [Required]
        public int ExpenseCategoryId { get; set; }

        [Required]
        [StringLength(10)]
        [RegularExpression("^(Monthly|Yearly)$")]
        public string PeriodType { get; set; } = "Monthly";

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Range(typeof(decimal), "0.01", "9999999999999999.99")]
        public decimal Amount { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; }

        public bool IsActive { get; set; } = true;

        [Required]
        public string CreatedByUserId { get; set; } = string.Empty;

        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public ExpenseCategory? ExpenseCategory { get; set; }

        public ApplicationUser? CreatedByUser { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Amount <= 0)
            {
                yield return new ValidationResult(
                    "Budget amount must be greater than zero.",
                    new[] { nameof(Amount) });
            }
            else if (decimal.Round(Amount, 2) != Amount)
            {
                yield return new ValidationResult(
                    "Budget amount cannot have more than two decimal places.",
                    new[] { nameof(Amount) });
            }

            if (PeriodType == "Monthly")
            {
                var firstDay = new DateTime(StartDate.Year, StartDate.Month, 1);
                var lastDay = firstDay.AddMonths(1).AddDays(-1);
                if (StartDate.Date != firstDay || EndDate.Date != lastDay)
                {
                    yield return new ValidationResult(
                        "A monthly budget must start on the first day and end on the last day of the same month.",
                        new[] { nameof(StartDate), nameof(EndDate) });
                }
            }
            else if (PeriodType == "Yearly")
            {
                var firstDay = new DateTime(StartDate.Year, 1, 1);
                var lastDay = new DateTime(StartDate.Year, 12, 31);
                if (StartDate.Date != firstDay || EndDate.Date != lastDay)
                {
                    yield return new ValidationResult(
                        "A yearly budget must start on January 1 and end on December 31 of the same year.",
                        new[] { nameof(StartDate), nameof(EndDate) });
                }
            }
            else
            {
                yield return new ValidationResult(
                    "Period type must be Monthly or Yearly.",
                    new[] { nameof(PeriodType) });
            }

            if (PeriodType is "Monthly" or "Yearly" && EndDate.Date < StartDate.Date)
            {
                yield return new ValidationResult(
                    "Budget end date must be on or after its start date.",
                    new[] { nameof(StartDate), nameof(EndDate) });
            }
        }
    }
}
