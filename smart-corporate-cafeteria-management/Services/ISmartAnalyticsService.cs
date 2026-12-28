using smart_corporate_cafeteria_management.ViewModels;

namespace smart_corporate_cafeteria_management.Services
{
    public interface ISmartAnalyticsService
    {
        Task<DateRangeAnalyticsSummaryViewModel> GetSummaryAsync(
            DateTime? startDate = null,
            DateTime? endDate = null,
            CancellationToken cancellationToken = default);
    }
}
