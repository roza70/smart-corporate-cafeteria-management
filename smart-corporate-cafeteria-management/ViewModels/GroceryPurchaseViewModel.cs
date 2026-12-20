
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace smart_corporate_cafeteria_management.ViewModels
{
    public class GroceryPurchaseViewModel
    {
        [Required(ErrorMessage = "Please select a supplier.")]
        public int SupplierId { get; set; }

        [Required(ErrorMessage = "Purchase date is required.")]
        [DataType(DataType.Date)]
        public DateTime PurchaseDate { get; set; } = DateTime.Today;

        [StringLength(500)]
        public string? Notes { get; set; }

        public List<SelectListItem> Suppliers { get; set; }
            = new List<SelectListItem>();

        public List<SelectListItem> InventoryItems { get; set; }
            = new List<SelectListItem>();

        public List<GroceryPurchaseItemInputModel> Items { get; set; }
            = new List<GroceryPurchaseItemInputModel>();
    }

    public class GroceryPurchaseItemInputModel
    {
        [Required(ErrorMessage = "Please select an inventory item.")]
        public int InventoryItemId { get; set; }

        [Required(ErrorMessage = "Quantity is required.")]
        [Range(0.01, 1000000,
            ErrorMessage = "Quantity must be greater than zero.")]
        public decimal Quantity { get; set; }

        [Required(ErrorMessage = "Unit is required.")]
        [StringLength(30)]
        public string Unit { get; set; } = string.Empty;

        [Required(ErrorMessage = "Unit price is required.")]
        [Range(0.01, 10000000,
            ErrorMessage = "Unit price must be greater than zero.")]
        public decimal UnitPrice { get; set; }

        [StringLength(100)]
        public string? BatchNumber { get; set; }

        // Receives manually typed date: dd-MM-yyyy
        [StringLength(10, ErrorMessage = "Expiry date cannot exceed 10 characters.")]
        public string? ExpiryDateText { get; set; }

        // Converted DateTime value used by the Controller and Database.
        public DateTime? ExpiryDate { get; set; }
    }
}
