
namespace smart_corporate_cafeteria_management.ViewModels
{
    public class PurchaseInvoiceViewModel
    {
        // Invoice Information
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime InvoiceDate { get; set; }

        // Purchase Information
        public int PurchaseId { get; set; }
        public string PurchaseNumber { get; set; } = string.Empty;
        public DateTime PurchaseDate { get; set; }
        public string? Notes { get; set; }
        public decimal TotalAmount { get; set; }

        // Supplier Information
        public string SupplierName { get; set; } = string.Empty;
        public string ContactPerson { get; set; } = string.Empty;
        public string SupplierPhone { get; set; } = string.Empty;
        public string SupplierEmail { get; set; } = string.Empty;
        public string SupplierAddress { get; set; } = string.Empty;

        // Purchase Items
        public List<PurchaseInvoiceItemViewModel> Items { get; set; }
            = new();

        // Payment Information
        public string PaymentStatus { get; set; } = "Pending";
        public DateTime? PaymentDate { get; set; }
        public string? PaymentMethod { get; set; }
        public string? GatewayTransactionId { get; set; }

        public bool IsPaid =>
            string.Equals(
                PaymentStatus,
                "Paid",
                StringComparison.OrdinalIgnoreCase
            );
    }

    public class PurchaseInvoiceItemViewModel
    {
        public string ItemName { get; set; } = string.Empty;
        public string? ItemCode { get; set; }

        public decimal Quantity { get; set; }
        public string Unit { get; set; } = string.Empty;

        public decimal UnitPrice { get; set; }
        public decimal TotalPrice { get; set; }

        public string? BatchNumber { get; set; }
        public DateTime? ExpiryDate { get; set; }
    }
}
