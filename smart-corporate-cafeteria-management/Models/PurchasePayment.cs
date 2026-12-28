
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace smart_corporate_cafeteria_management.Models
{
    public class PurchasePayment
    {
        [Key]
        public int PurchasePaymentId { get; set; }

        // Related Grocery Purchase
        [Required]
        public int PurchaseId { get; set; }

        // Payment Amount
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Range(0.01, 100000000)]
        public decimal Amount { get; set; }

        // Unique merchant-generated transaction ID
        [Required]
        [StringLength(100)]
        public string MerchantTransactionId { get; set; }
            = string.Empty;

        // SSLCommerz transaction ID
        [StringLength(100)]
        public string? GatewayTransactionId { get; set; }

        // Pending, Paid, Failed, Cancelled, MockPaid
        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Pending";

        // Payment provider: SSLCommerz or Mock
        [Required]
        [StringLength(50)]
        public string PaymentMethod { get; set; } = "SSLCommerz";

        // Sandbox, Production or Mock payment mode
        [Required]
        [StringLength(30)]
        public string PaymentMode { get; set; } = "Production";

        // Date when payment was successfully verified
        public DateTime? PaymentDate { get; set; }

        // Date when payment record was created
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // User who initiated payment
        [Required]
        public string InitiatedByUserId { get; set; }
            = string.Empty;

        // Navigation Properties
        public GroceryPurchase? GroceryPurchase { get; set; }

        public ApplicationUser? InitiatedByUser { get; set; }
    }
}
