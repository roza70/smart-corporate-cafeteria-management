using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.ViewModels
{
    public sealed class SmartAnalyticsOverviewViewModel
    {
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; }

        public int TotalEmployees { get; set; }

        public int TotalDepartments { get; set; }

        public int PublishedMenus { get; set; }

        public DateRangeAnalyticsSummaryViewModel Analytics { get; set; } = null!;
    }
}
