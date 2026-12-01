
namespace smart_corporate_cafeteria_management.ViewModels
{
    public class MealDemandReportViewModel
    {
        public string ReportTitle { get; set; } = "";

        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }

        public List<DailyMealDemandReportRow> DailyReports { get; set; }
            = new();

        public int TotalExpectedMeals =>
            DailyReports.Sum(x => x.ExpectedMeals);

        public int TotalActualCollections =>
            DailyReports.Sum(x => x.ActualCollections);

        public int TotalRemainingMeals =>
            DailyReports.Sum(x => x.RemainingMeals);

        public int TotalExtraMeals =>
            DailyReports.Sum(x => x.ExtraMeals);
    }

    public class DailyMealDemandReportRow
    {
        public DateTime ReportDate { get; set; }

        public int ExpectedMeals { get; set; }

        public int ActualCollections { get; set; }

        public int RemainingMeals =>
            Math.Max(ExpectedMeals - ActualCollections, 0);

        public int ExtraMeals =>
            Math.Max(ActualCollections - ExpectedMeals, 0);
    }
}
