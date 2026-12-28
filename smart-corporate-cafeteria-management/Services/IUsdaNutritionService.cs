using smart_corporate_cafeteria_management.Models;

namespace smart_corporate_cafeteria_management.Services
{
    public interface IUsdaNutritionService
    {
        Task<bool> IsDatasetAvailableAsync();

        Task<int> GetFoodRecordCountAsync();

        Task<UsdaImportResult> ImportNutritionAsync();
    }
}