
using smart_corporate_cafeteria_management.Models;

namespace smart_corporate_cafeteria_management.ViewModels
{
    public class FoodWasteHistoryViewModel
    {
        // Filter values
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string? SearchFood { get; set; }

        // Filtered records
        public List<FoodWaste> FoodWastes { get; set; }
            = new List<FoodWaste>();

        // Summary values
        public decimal TotalPreparedGrams { get; set; }
        public decimal TotalServedGrams { get; set; }
        public decimal TotalEdibleSurplusGrams { get; set; }
        public decimal TotalUnsafeWasteGrams { get; set; }

        public decimal TotalWasteGrams =>
            TotalEdibleSurplusGrams + TotalUnsafeWasteGrams;

        public decimal WastePercentage =>
            TotalPreparedGrams > 0
                ? (TotalWasteGrams / TotalPreparedGrams) * 100
                : 0;
    }
}
