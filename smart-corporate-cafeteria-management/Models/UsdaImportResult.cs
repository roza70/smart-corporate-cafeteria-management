namespace smart_corporate_cafeteria_management.Models
{
    public class UsdaImportResult
    {
        public int TotalIngredients { get; set; }

        public int ImportedCount { get; set; }

        public int AlreadyExistsCount { get; set; }

        public int NeedsReviewCount { get; set; }

        public int NotMatchedCount { get; set; }

        public List<UsdaImportItemResult> Items { get; set; } = new();
    }

    public class UsdaImportItemResult
    {
        public int IngredientId { get; set; }

        public string IngredientName { get; set; } = string.Empty;

        public int? FdcId { get; set; }

        public string? UsdaFoodDescription { get; set; }

        public string Status { get; set; } = string.Empty;

        public string? Message { get; set; }
    }
}
