using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.Models
{
    public class FoodItem
    {
        public int FoodItemId { get; set; }

        public string FoodName { get; set; } = string.Empty;

        public int CategoryID { get; set; }

        public string? Description { get; set; }

        [StringLength(300)]
        public string? ImagePath { get; set; }

        // Food Item Status
        // New Food Items will be Active by default.
        public bool IsActive { get; set; } = true;

        // Relationship with FoodCategory
        public FoodCategory? FoodCategory { get; set; }
    }
}
