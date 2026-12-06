using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.Models
{
    public class InventoryCategory
    {
        [Key]
        public int InventoryCategoryId { get; set; }

        [Required]
        [StringLength(100)]
        public string CategoryName { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation Property
        public ICollection<InventoryItem> InventoryItems { get; set; }
            = new List<InventoryItem>();
    }
}