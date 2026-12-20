
using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.ViewModels
{
    public class PurchasePaymentViewModel
    {
        [Required]
        public int PurchaseId { get; set; }

        [Display(Name = "Purchase Number")]
        public string PurchaseNumber { get; set; } = string.Empty;

        [Display(Name = "Supplier")]
        public string SupplierName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Payment amount is required.")]
        [Range(0.01, 100000000,
            ErrorMessage = "Payment amount must be greater than zero.")]
        [DataType(DataType.Currency)]
        [Display(Name = "Payment Amount")]
        public decimal Amount { get; set; }

        [Display(Name = "Payment Method")]
        public string PaymentMethod { get; set; } = "SSLCommerz";

        [StringLength(500)]
        [Display(Name = "Payment Description")]
        public string? Description { get; set; }
    }
}
