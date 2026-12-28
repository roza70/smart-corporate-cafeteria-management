using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.ViewModels;

namespace smart_corporate_cafeteria_management.Services
{
    public sealed class SmartAnalyticsService : ISmartAnalyticsService
    {
        private const string ApprovedCollectionStatus = "Approved";
        private const string PaidPurchasePaymentStatus = "Paid";

        private readonly CafeteriaDbContext _context;
        private readonly IExpenseManagementService _expenseManagementService;

        public SmartAnalyticsService(
            CafeteriaDbContext context,
            IExpenseManagementService expenseManagementService)
        {
            _context = context;
            _expenseManagementService = expenseManagementService;
        }

        public async Task<DateRangeAnalyticsSummaryViewModel> GetSummaryAsync(
            DateTime? startDate = null,
            DateTime? endDate = null,
            CancellationToken cancellationToken = default)
        {
            DateTime rangeStart = (startDate ?? DateTime.Today.AddDays(-29)).Date;
            DateTime rangeEnd = (endDate ?? DateTime.Today).Date;

            if (rangeEnd < rangeStart)
            {
                throw new ArgumentException(
                    "The analytics end date must be on or after the start date.",
                    nameof(endDate));
            }

            DateTime rangeEndExclusive = rangeEnd.AddDays(1);

            var mealDemand = await GetMealDemandSummaryAsync(
                rangeStart,
                rangeEnd,
                rangeEndExclusive,
                cancellationToken);
            var foodWaste = await GetFoodWasteSummaryAsync(
                rangeStart,
                rangeEnd,
                rangeEndExclusive,
                cancellationToken);
            var procurement = await GetProcurementSummaryAsync(
                rangeStart,
                rangeEnd,
                rangeEndExclusive,
                cancellationToken);
            var inventory = await GetInventorySummaryAsync(
                rangeStart,
                rangeEndExclusive,
                cancellationToken);
            var budgetAndExpenses = await GetBudgetExpenseSummaryAsync(
                rangeStart,
                rangeEnd,
                cancellationToken);
            var feedback = await GetEmployeeFeedbackSummaryAsync(
                rangeStart,
                rangeEndExclusive,
                cancellationToken);

            return new DateRangeAnalyticsSummaryViewModel(
                new AnalyticsDateRangeViewModel(rangeStart, rangeEnd),
                mealDemand,
                foodWaste,
                procurement,
                inventory,
                budgetAndExpenses,
                feedback);
        }

        private async Task<MealDemandSummaryViewModel> GetMealDemandSummaryAsync(
            DateTime start,
            DateTime end,
            DateTime endExclusive,
            CancellationToken cancellationToken)
        {
            var demandByDate = await _context.DailyMealDemands
                .AsNoTracking()
                .Where(item => item.DemandDate >= start && item.DemandDate < endExclusive)
                .GroupBy(item => item.DemandDate.Date)
                .Select(group => new
                {
                    Date = group.Key,
                    ExpectedMeals = group.Sum(item => item.ExpectedMeals)
                })
                .ToDictionaryAsync(item => item.Date, item => item.ExpectedMeals, cancellationToken);

            var approvedByDate = await _context.MealCollections
                .AsNoTracking()
                .Where(item =>
                    item.CollectionDate >= start &&
                    item.CollectionDate < endExclusive &&
                    item.Status == ApprovedCollectionStatus)
                .GroupBy(item => item.CollectionDate.Date)
                .Select(group => new { Date = group.Key, Count = group.Count() })
                .ToDictionaryAsync(item => item.Date, item => item.Count, cancellationToken);

            var dailyTrends = demandByDate.Keys
                .Union(approvedByDate.Keys)
                .OrderBy(date => date)
                .Select(date =>
                {
                    bool hasDemandPlan = demandByDate.TryGetValue(date, out int expected);
                    int approved = approvedByDate.GetValueOrDefault(date);
                    return new DailyMealDemandTrendViewModel(
                        date,
                        hasDemandPlan ? expected : null,
                        approved,
                        hasDemandPlan ? approved - expected : null);
                })
                .ToList();

            var weeklyTrends = dailyTrends
                .GroupBy(day => GetMonday(day.Date))
                .OrderBy(week => week.Key)
                .Select(week =>
                {
                    DateTime weekStart = week.Key;
                    DateTime weekEnd = weekStart.AddDays(6);
                    DateTime visibleStart = weekStart < start ? start : weekStart;
                    DateTime visibleEnd = weekEnd > end ? end : weekEnd;
                    int daysInRange = (visibleEnd - visibleStart).Days + 1;
                    int plannedDays = week.Count(day => day.ExpectedMeals.HasValue);
                    int expected = week.Sum(day => day.ExpectedMeals ?? 0);
                    int approved = week.Sum(day => day.ApprovedCollections);

                    return new WeeklyMealDemandTrendViewModel(
                        weekStart,
                        weekEnd,
                        daysInRange,
                        plannedDays,
                        plannedDays == 0 ? null : expected,
                        approved,
                        plannedDays == daysInRange ? approved - expected : null);
                })
                .ToList();

            int demandPlanDays = demandByDate.Count;
            int expectedMeals = demandByDate.Values.Sum();
            int approvedCollections = approvedByDate.Values.Sum();
            var plannedDays = dailyTrends
                .Where(day => day.ExpectedMeals.HasValue)
                .ToList();
            var peakDemandDay = plannedDays
                .OrderByDescending(day => day.ExpectedMeals)
                .ThenBy(day => day.Date)
                .FirstOrDefault();
            var lowestDemandDay = plannedDays
                .OrderBy(day => day.ExpectedMeals)
                .ThenBy(day => day.Date)
                .FirstOrDefault();
            var highestGapDay = plannedDays
                .OrderByDescending(day => Math.Abs(day.CollectionVariance!.Value))
                .ThenBy(day => day.Date)
                .FirstOrDefault();

            var comparison = await GetPeriodComparisonAsync(
                start,
                end,
                demandPlanDays,
                expectedMeals,
                cancellationToken);
            string weeklyTrendMessage = GetWeeklyTrendMessage(weeklyTrends);
            var recommendations = BuildOperationalRecommendations(
                dailyTrends,
                comparison);

            return new MealDemandSummaryViewModel(
                demandPlanDays,
                expectedMeals,
                approvedCollections,
                approvedCollections - expectedMeals,
                demandPlanDays == 0 ? null : (decimal)expectedMeals / demandPlanDays,
                expectedMeals == 0 ? null : (decimal)approvedCollections / expectedMeals * 100m,
                dailyTrends,
                weeklyTrends,
                new MealDemandInsightsViewModel(
                    ToDayInsight(peakDemandDay),
                    ToDayInsight(lowestDemandDay),
                    ToDayInsight(highestGapDay),
                    comparison,
                    weeklyTrendMessage,
                    recommendations));
        }

        private async Task<DemandComparisonInsightViewModel> GetPeriodComparisonAsync(
            DateTime start,
            DateTime end,
            int currentPlanDays,
            int currentExpectedMeals,
            CancellationToken cancellationToken)
        {
            int periodDays = (end - start).Days + 1;
            if (periodDays <= 0 || start.Ticks < TimeSpan.FromDays(periodDays).Ticks)
            {
                return UnavailablePeriodComparison();
            }

            DateTime previousStart = start.AddDays(-periodDays);
            var previousPeriod = await _context.DailyMealDemands
                .AsNoTracking()
                .Where(item => item.DemandDate >= previousStart && item.DemandDate < start)
                .GroupBy(_ => 1)
                .Select(group => new
                {
                    PlanDays = group.Count(),
                    ExpectedMeals = group.Sum(item => item.ExpectedMeals)
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (currentPlanDays != periodDays || previousPeriod?.PlanDays != periodDays)
            {
                return UnavailablePeriodComparison();
            }

            int previousExpectedMeals = previousPeriod.ExpectedMeals;
            decimal changePercentage = previousExpectedMeals == 0
                ? 0m
                : (decimal)(currentExpectedMeals - previousExpectedMeals) /
                  previousExpectedMeals * 100m;
            string direction = currentExpectedMeals > previousExpectedMeals
                ? "increased"
                : currentExpectedMeals < previousExpectedMeals
                    ? "declined"
                    : "did not change";
            string message = $"Expected demand {direction} compared with the previous {periodDays}-day period.";

            return new DemandComparisonInsightViewModel(
                true,
                currentExpectedMeals,
                previousExpectedMeals,
                changePercentage,
                message);
        }

        private static DemandComparisonInsightViewModel UnavailablePeriodComparison() =>
            new(
                false,
                null,
                null,
                null,
                "Insufficient complete daily demand plans for a valid previous-period comparison.");

        private static string GetWeeklyTrendMessage(
            IReadOnlyList<WeeklyMealDemandTrendViewModel> weeklyTrends)
        {
            var comparableWeeks = weeklyTrends
                .Where(week => week.DaysInRange == 7 && week.DemandPlanDays == 7)
                .OrderBy(week => week.WeekStartDate)
                .ToList();

            for (int index = comparableWeeks.Count - 1; index > 0; index--)
            {
                var current = comparableWeeks[index];
                var previous = comparableWeeks[index - 1];
                if (current.WeekStartDate != previous.WeekStartDate.AddDays(7))
                {
                    continue;
                }

                string direction = current.ExpectedMeals > previous.ExpectedMeals
                    ? "increased"
                    : current.ExpectedMeals < previous.ExpectedMeals
                        ? "declined"
                        : "was unchanged";
                return $"Expected meals {direction} from {previous.ExpectedMeals:N0} to {current.ExpectedMeals:N0} across the latest two complete planned weeks.";
            }

            return "Insufficient consecutive complete weekly demand plans to compare weekly demand.";
        }

        private static IReadOnlyList<string> BuildOperationalRecommendations(
            IReadOnlyList<DailyMealDemandTrendViewModel> dailyTrends,
            DemandComparisonInsightViewModel comparison)
        {
            var recommendations = new List<string>();
            var plannedDays = dailyTrends
                .Where(day => day.ExpectedMeals.HasValue)
                .OrderBy(day => day.Date)
                .ToList();

            if (plannedDays.Count == 0)
            {
                recommendations.Add(
                    "Insufficient data: no daily demand plans are recorded in this range, so demand and collection gaps cannot be assessed.");
                recommendations.Add(comparison.Message);
                return recommendations;
            }

            var increases = plannedDays
                .Zip(plannedDays.Skip(1), (previous, current) => new { Previous = previous, Current = current })
                .Where(pair =>
                    pair.Current.Date == pair.Previous.Date.AddDays(1) &&
                    pair.Current.ExpectedMeals > pair.Previous.ExpectedMeals)
                .Take(3)
                .ToList();

            foreach (var increase in increases)
            {
                recommendations.Add(
                    $"Expected demand increased from {increase.Previous.ExpectedMeals:N0} to {increase.Current.ExpectedMeals:N0} meals between {increase.Previous.Date:dd MMM} and {increase.Current.Date:dd MMM}; review preparation planning for the higher day.");
            }

            if (increases.Count == 0)
            {
                recommendations.Add(
                    "Insufficient consecutive daily demand plans to identify a day-to-day increase in expected meals.");
            }

            var significantGaps = plannedDays
                .Select(day => new
                {
                    Day = day,
                    Gap = Math.Abs(day.CollectionVariance!.Value),
                    Threshold = Math.Max(5, (int)Math.Ceiling(day.ExpectedMeals!.Value * 0.20m))
                })
                .Where(item => item.Gap >= item.Threshold)
                .OrderByDescending(item => item.Gap)
                .ThenBy(item => item.Day.Date)
                .Take(3)
                .ToList();

            foreach (var item in significantGaps)
            {
                string gapType = item.Day.CollectionVariance < 0
                    ? "below"
                    : "above";
                recommendations.Add(
                    $"{item.Day.Date:dd MMM}: approved collections were {item.Gap:N0} {gapType} expected meals ({item.Day.ApprovedCollections:N0} approved vs {item.Day.ExpectedMeals:N0} expected). Review meal preparation planning for this significant gap.");
            }

            if (significantGaps.Count == 0)
            {
                recommendations.Add(
                    "No recorded day met the significant collection-gap rule (at least the greater of 5 meals or 20% of expected meals). Continue monitoring expected meals against approved collections.");
            }

            if (!comparison.IsAvailable)
            {
                recommendations.Add(comparison.Message);
            }

            return recommendations;
        }

        private static MealDemandDayInsightViewModel? ToDayInsight(
            DailyMealDemandTrendViewModel? day) =>
            day?.ExpectedMeals is int expected && day.CollectionVariance is int variance
                ? new MealDemandDayInsightViewModel(
                    day.Date,
                    expected,
                    day.ApprovedCollections,
                    variance)
                : null;

        private static DateTime GetMonday(DateTime date) =>
            date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

        private async Task<FoodWasteSummaryViewModel> GetFoodWasteSummaryAsync(
            DateTime start,
            DateTime end,
            DateTime endExclusive,
            CancellationToken cancellationToken)
        {
            var dailyTotals = await _context.FoodWastes
                .AsNoTracking()
                .Where(item => item.WasteDate >= start && item.WasteDate < endExclusive)
                .GroupBy(item => item.WasteDate.Date)
                .Select(group => new
                {
                    Date = group.Key,
                    RecordCount = group.Count(),
                    Prepared = group.Sum(item => item.PreparedQuantityGrams),
                    Served = group.Sum(item => item.ServedQuantityGrams),
                    EdibleSurplus = group.Sum(item => item.EdibleSurplusGrams),
                    UnsafeWaste = group.Sum(item => item.UnsafeWasteGrams)
                })
                .OrderBy(item => item.Date)
                .ToListAsync(cancellationToken);

            var dailyTrends = dailyTotals
                .Select(day =>
                {
                    decimal totalWaste = day.EdibleSurplus + day.UnsafeWaste;
                    return new DailyFoodWasteTrendViewModel(
                        day.Date,
                        day.RecordCount,
                        day.Prepared,
                        day.EdibleSurplus,
                        day.UnsafeWaste,
                        totalWaste,
                        day.Prepared == 0m ? 0m : totalWaste / day.Prepared * 100m);
                })
                .ToList();

            int recordCount = dailyTotals.Sum(day => day.RecordCount);
            decimal prepared = dailyTotals.Sum(day => day.Prepared);
            decimal served = dailyTotals.Sum(day => day.Served);
            decimal edibleSurplus = dailyTotals.Sum(day => day.EdibleSurplus);
            decimal unsafeWaste = dailyTotals.Sum(day => day.UnsafeWaste);
            decimal totalWaste = edibleSurplus + unsafeWaste;
            decimal? averageDailyWaste = dailyTrends.Count == 0
                ? null
                : totalWaste / dailyTrends.Count;

            var highestWasteDay = dailyTrends
                .OrderByDescending(day => day.TotalWasteGrams)
                .ThenBy(day => day.Date)
                .FirstOrDefault();
            var lowestWasteDay = dailyTrends
                .OrderBy(day => day.TotalWasteGrams)
                .ThenBy(day => day.Date)
                .FirstOrDefault();

            var periodComparison = await GetFoodWastePeriodComparisonAsync(
                start,
                end,
                totalWaste,
                recordCount,
                cancellationToken);
            var recommendations = BuildFoodWasteRecommendations(
                dailyTrends,
                periodComparison);

            return new FoodWasteSummaryViewModel(
                recordCount,
                prepared,
                served,
                edibleSurplus,
                unsafeWaste,
                totalWaste,
                prepared == 0m ? 0m : totalWaste / prepared * 100m,
                prepared == 0m ? 0m : edibleSurplus / prepared * 100m,
                prepared == 0m ? 0m : unsafeWaste / prepared * 100m,
                averageDailyWaste,
                dailyTrends,
                new FoodWasteInsightsViewModel(
                    ToFoodWasteDayInsight(highestWasteDay),
                    ToFoodWasteDayInsight(lowestWasteDay),
                    periodComparison,
                    recommendations));
        }

        private async Task<FoodWastePeriodComparisonViewModel>
            GetFoodWastePeriodComparisonAsync(
                DateTime start,
                DateTime end,
                decimal currentWaste,
                int currentRecordCount,
                CancellationToken cancellationToken)
        {
            int periodDays = (end - start).Days + 1;
            if (currentRecordCount == 0 ||
                periodDays <= 0 ||
                start.Ticks < TimeSpan.FromDays(periodDays).Ticks)
            {
                return UnavailableFoodWasteComparison(currentWaste);
            }

            DateTime previousStart = start.AddDays(-periodDays);
            var previous = await _context.FoodWastes
                .AsNoTracking()
                .Where(item => item.WasteDate >= previousStart && item.WasteDate < start)
                .GroupBy(_ => 1)
                .Select(group => new
                {
                    RecordCount = group.Count(),
                    EdibleSurplus = group.Sum(item => item.EdibleSurplusGrams),
                    UnsafeWaste = group.Sum(item => item.UnsafeWasteGrams)
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (previous is null || previous.RecordCount == 0)
            {
                return UnavailableFoodWasteComparison(currentWaste);
            }

            decimal previousWaste = previous.EdibleSurplus + previous.UnsafeWaste;
            decimal? changePercentage = previousWaste == 0m
                ? null
                : (currentWaste - previousWaste) / previousWaste * 100m;
            string message = previousWaste == 0m
                ? currentWaste == 0m
                    ? "The previous equivalent period has records with zero recorded waste; percentage change is unavailable."
                    : $"Recorded waste changed from 0 to {currentWaste / 1000m:N2} kg; percentage change is unavailable because previous-period waste was zero."
                : currentWaste > previousWaste
                    ? $"Recorded waste increased by {changePercentage!.Value:N1}% compared with the previous equivalent period."
                    : currentWaste < previousWaste
                        ? $"Recorded waste decreased by {Math.Abs(changePercentage!.Value):N1}% compared with the previous equivalent period."
                        : "Recorded waste was unchanged from the previous equivalent period.";

            return new FoodWastePeriodComparisonViewModel(
                true,
                currentWaste,
                previousWaste,
                changePercentage,
                message);
        }

        private static FoodWastePeriodComparisonViewModel UnavailableFoodWasteComparison(
            decimal currentWaste) =>
            new(
                false,
                currentWaste,
                0m,
                null,
                "Insufficient current or historical food-waste records for an equivalent-period comparison.");

        private static IReadOnlyList<string> BuildFoodWasteRecommendations(
            IReadOnlyList<DailyFoodWasteTrendViewModel> dailyTrends,
            FoodWastePeriodComparisonViewModel comparison)
        {
            var recommendations = new List<string>();
            if (dailyTrends.Count == 0)
            {
                recommendations.Add(
                    "Insufficient data: no FoodWaste records are available in this date range, so daily waste patterns cannot be assessed.");
                recommendations.Add(comparison.Message);
                return recommendations;
            }

            var highestWasteDay = dailyTrends
                .OrderByDescending(day => day.TotalWasteGrams)
                .ThenBy(day => day.Date)
                .First();
            if (highestWasteDay.TotalWasteGrams > 0m)
            {
                recommendations.Add(
                    $"Review preparation planning for {highestWasteDay.Date:dd MMM yyyy}, the highest recorded waste day ({highestWasteDay.TotalWasteGrams / 1000m:N2} kg total: {highestWasteDay.EdibleSurplusGrams / 1000m:N2} kg edible surplus and {highestWasteDay.UnsafeWasteGrams / 1000m:N2} kg unsafe waste).");
            }

            var highestEdibleSurplusDay = dailyTrends
                .OrderByDescending(day => day.EdibleSurplusGrams)
                .ThenBy(day => day.Date)
                .First();
            if (highestEdibleSurplusDay.EdibleSurplusGrams > 0m)
            {
                recommendations.Add(
                    $"Review prepared quantities for {highestEdibleSurplusDay.Date:dd MMM yyyy}, which has the highest recorded edible surplus ({highestEdibleSurplusDay.EdibleSurplusGrams / 1000m:N2} kg). Edible surplus remains separate from unsafe waste.");
            }

            var highestUnsafeWasteDay = dailyTrends
                .OrderByDescending(day => day.UnsafeWasteGrams)
                .ThenBy(day => day.Date)
                .First();
            if (highestUnsafeWasteDay.UnsafeWasteGrams > 0m)
            {
                recommendations.Add(
                    $"Review preparation and handling records for {highestUnsafeWasteDay.Date:dd MMM yyyy}, which has the highest recorded unsafe waste ({highestUnsafeWasteDay.UnsafeWasteGrams / 1000m:N2} kg).");
            }

            if (dailyTrends.All(day => day.TotalWasteGrams == 0m))
            {
                recommendations.Add(
                    "FoodWaste records exist, but no edible surplus or unsafe waste quantity was recorded in this range.");
            }

            if (!comparison.IsAvailable)
            {
                recommendations.Add(comparison.Message);
            }

            return recommendations;
        }

        private static FoodWasteDayInsightViewModel? ToFoodWasteDayInsight(
            DailyFoodWasteTrendViewModel? day) =>
            day is null
                ? null
                : new FoodWasteDayInsightViewModel(
                    day.Date,
                    day.RecordCount,
                    day.PreparedGrams,
                    day.EdibleSurplusGrams,
                    day.UnsafeWasteGrams,
                    day.TotalWasteGrams,
                    day.WastePercentage);

        private async Task<ProcurementSummaryViewModel> GetProcurementSummaryAsync(
            DateTime start,
            DateTime end,
            DateTime endExclusive,
            CancellationToken cancellationToken)
        {
            var purchases = _context.GroceryPurchases
                .AsNoTracking()
                .Where(item => item.PurchaseDate >= start && item.PurchaseDate < endExclusive);

            var purchaseTotals = await purchases
                .GroupBy(_ => 1)
                .Select(group => new
                {
                    Count = group.Count(),
                    Amount = group.Sum(item => item.TotalAmount),
                    SupplierCount = group.Select(item => item.SupplierId).Distinct().Count()
                })
                .SingleOrDefaultAsync(cancellationToken);

            var dailyTrends = await purchases
                .GroupBy(item => item.PurchaseDate.Date)
                .Select(group => new PurchaseTrendPointViewModel(
                    group.Key,
                    group.Count(),
                    group.Sum(item => item.TotalAmount)))
                .OrderBy(item => item.PeriodStartDate)
                .ToListAsync(cancellationToken);

            var monthlyRows = await purchases
                .GroupBy(item => new
                {
                    Year = item.PurchaseDate.Year,
                    Month = item.PurchaseDate.Month
                })
                .Select(group => new
                {
                    group.Key.Year,
                    group.Key.Month,
                    PurchaseCount = group.Count(),
                    PurchaseAmount = group.Sum(item => item.TotalAmount)
                })
                .OrderBy(item => item.Year)
                .ThenBy(item => item.Month)
                .ToListAsync(cancellationToken);
            var monthlyTrends = monthlyRows
                .Select(item => new PurchaseTrendPointViewModel(
                    new DateTime(item.Year, item.Month, 1),
                    item.PurchaseCount,
                    item.PurchaseAmount))
                .ToList();

            var supplierSummaries = await purchases
                .GroupBy(item => new
                {
                    item.SupplierId,
                    SupplierName = item.Supplier == null
                        ? "Supplier unavailable"
                        : item.Supplier.SupplierName
                })
                .Select(group => new SupplierPurchaseSummaryViewModel(
                    group.Key.SupplierId,
                    group.Key.SupplierName,
                    group.Count(),
                    group.Sum(item => item.TotalAmount)))
                .OrderByDescending(item => item.PurchaseAmount)
                .ThenBy(item => item.SupplierName)
                .ToListAsync(cancellationToken);

            var paymentRows = await _context.PurchasePayments
                .AsNoTracking()
                .Where(payment =>
                    payment.GroceryPurchase!.PurchaseDate >= start &&
                    payment.GroceryPurchase.PurchaseDate < endExclusive)
                .GroupBy(payment => new
                {
                    payment.Status,
                    payment.PaymentMode
                })
                .Select(group => new
                {
                    group.Key.Status,
                    group.Key.PaymentMode,
                    Count = group.Count(),
                })
                .ToListAsync(cancellationToken);

            var paymentStatusDistribution = paymentRows
                .GroupBy(item => string.IsNullOrWhiteSpace(item.Status)
                    ? "Unknown"
                    : item.Status.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(group => new PurchasePaymentStatusSummaryViewModel(
                    group.Key,
                    group.Sum(item => item.Count)))
                .OrderBy(item => item.Status)
                .ToList();

            var paymentModeDistribution = paymentRows
                .GroupBy(item => NormalizePaymentMode(item.PaymentMode), StringComparer.OrdinalIgnoreCase)
                .Select(group => new PurchasePaymentModeSummaryViewModel(
                    group.Key,
                    group.Sum(item => item.Count)))
                .OrderBy(item => item.PaymentMode)
                .ToList();

            var allocationSummary = await _expenseManagementService
                .GetGroceryPurchasePaymentSummaryAsync(start, end, cancellationToken);

            int purchaseCount = purchaseTotals?.Count ?? 0;
            decimal purchaseAmount = purchaseTotals?.Amount ?? 0m;
            int paidPaymentRecordCount = paymentStatusDistribution
                .Where(item => string.Equals(item.Status, PaidPurchasePaymentStatus, StringComparison.OrdinalIgnoreCase))
                .Sum(item => item.PaymentRecordCount);
            int unreconciledPaidPaymentCount = Math.Max(
                paidPaymentRecordCount - allocationSummary.ValidAllocationCount,
                0);
            decimal? averagePurchaseValue = purchaseCount == 0
                ? null
                : purchaseAmount / purchaseCount;
            decimal? paymentCompletionRate = purchaseCount == 0
                ? null
                : (decimal)allocationSummary.FullyPaidPurchaseCount / purchaseCount * 100m;

            ProcurementDayInsightViewModel? highestSpendingDay = dailyTrends
                .OrderByDescending(item => item.PurchaseAmount)
                .ThenBy(item => item.PeriodStartDate)
                .Select(item => new ProcurementDayInsightViewModel(
                    item.PeriodStartDate,
                    item.PurchaseCount,
                    item.PurchaseAmount))
                .FirstOrDefault();
            ProcurementSupplierInsightViewModel? highestSpendingSupplier = supplierSummaries
                .Select(item => new ProcurementSupplierInsightViewModel(
                    item.SupplierName,
                    item.PurchaseCount,
                    item.PurchaseAmount))
                .FirstOrDefault();

            var recommendations = BuildProcurementRecommendations(
                purchaseCount,
                allocationSummary,
                unreconciledPaidPaymentCount,
                highestSpendingDay,
                highestSpendingSupplier,
                paymentCompletionRate);

            return new ProcurementSummaryViewModel(
                purchaseCount,
                purchaseTotals?.SupplierCount ?? 0,
                purchaseAmount,
                averagePurchaseValue,
                allocationSummary.ConfirmedAllocatedPaidAmount,
                allocationSummary.OutstandingPurchaseAmount,
                allocationSummary.FullyPaidPurchaseCount,
                unreconciledPaidPaymentCount,
                paymentCompletionRate,
                dailyTrends,
                monthlyTrends,
                supplierSummaries,
                paymentStatusDistribution,
                paymentModeDistribution,
                new ProcurementInsightsViewModel(
                    highestSpendingDay,
                    highestSpendingSupplier,
                    recommendations));
        }

        private static string NormalizePaymentMode(string? paymentMode) =>
            paymentMode?.Trim().ToUpperInvariant() switch
            {
                "SANDBOX" => "Sandbox",
                "PRODUCTION" or "REAL" => "Production / Real",
                "MOCK" => "Mock",
                null or "" => "Other / Unknown",
                _ => "Other / Unknown"
            };

        private static IReadOnlyList<string> BuildProcurementRecommendations(
            int purchaseCount,
            GroceryPurchasePaymentSummary allocations,
            int unreconciledPaidPaymentCount,
            ProcurementDayInsightViewModel? highestSpendingDay,
            ProcurementSupplierInsightViewModel? highestSpendingSupplier,
            decimal? paymentCompletionRate)
        {
            var recommendations = new List<string>();
            if (purchaseCount == 0)
            {
                recommendations.Add(
                    "No grocery purchases are recorded in this date range; purchase trends and supplier comparisons are unavailable.");
                return recommendations;
            }

            if (allocations.OutstandingPurchaseAmount > 0m)
            {
                recommendations.Add(
                    $"Review purchase settlement and reconciliation: ৳{allocations.OutstandingPurchaseAmount:N2} remains outstanding after valid ExpensePayment allocations.");
            }

            if (unreconciledPaidPaymentCount > 0)
            {
                recommendations.Add(
                    $"Review {unreconciledPaidPaymentCount:N0} Paid PurchasePayment record(s) without a matching valid ExpensePayment allocation; they are excluded from confirmed allocated paid totals.");
            }

            if (highestSpendingDay is not null && highestSpendingDay.PurchaseAmount > 0m)
            {
                recommendations.Add(
                    $"The highest recorded purchase spend was ৳{highestSpendingDay.PurchaseAmount:N2} on {highestSpendingDay.Date:dd MMM yyyy}; review the purchase records for that day.");
            }

            if (highestSpendingSupplier is not null && highestSpendingSupplier.PurchaseAmount > 0m)
            {
                recommendations.Add(
                    $"{highestSpendingSupplier.SupplierName} has the highest recorded supplier spend at ৳{highestSpendingSupplier.PurchaseAmount:N2} across {highestSpendingSupplier.PurchaseCount:N0} purchase(s) in this range.");
            }

            if (paymentCompletionRate is decimal completionRate)
            {
                recommendations.Add(completionRate >= 100m
                    ? "Every purchase in this date range is fully covered by valid ExpensePayment allocations."
                    : $"Payment completion is {completionRate:N1}% based only on purchases fully covered by valid ExpensePayment allocations.");
            }

            return recommendations;
        }

        private async Task<InventorySummaryViewModel> GetInventorySummaryAsync(
            DateTime start,
            DateTime endExclusive,
            CancellationToken cancellationToken)
        {
            DateTime today = DateTime.Today;
            DateTime nearExpiryThrough = today.AddDays(30);

            var itemRows = await _context.InventoryItems
                .AsNoTracking()
                .Where(item => item.IsActive)
                .Select(item => new
                {
                    item.InventoryItemId,
                    item.ItemName,
                    CategoryName = item.InventoryCategory!.CategoryName,
                    item.Unit,
                    item.MinimumStockLevel,
                    item.ReorderLevel,
                })
                .ToListAsync(cancellationToken);

            var batchRows = await _context.InventoryBatches
                .AsNoTracking()
                .Where(batch => batch.InventoryItem != null && batch.InventoryItem.IsActive)
                .GroupBy(batch => batch.InventoryItemId)
                .Select(group => new
                {
                    InventoryItemId = group.Key,
                    CurrentStock = group.Sum(batch => batch.RemainingQuantity),
                    UsableStock = group.Sum(batch =>
                        batch.RemainingQuantity > 0m &&
                        (!batch.ExpiryDate.HasValue || batch.ExpiryDate.Value >= today)
                            ? batch.RemainingQuantity
                            : 0m),
                    ExpiredStock = group.Sum(batch =>
                        batch.RemainingQuantity > 0m &&
                        batch.ExpiryDate.HasValue &&
                        batch.ExpiryDate.Value < today
                            ? batch.RemainingQuantity
                            : 0m),
                    NearExpiryStock = group.Sum(batch =>
                        batch.RemainingQuantity > 0m &&
                        batch.ExpiryDate.HasValue &&
                        batch.ExpiryDate.Value >= today &&
                        batch.ExpiryDate.Value <= nearExpiryThrough
                            ? batch.RemainingQuantity
                            : 0m)
                })
                .ToListAsync(cancellationToken);

            var batchByItem = batchRows.ToDictionary(item => item.InventoryItemId);
            var currentStockByItem = itemRows
                .Select(item =>
                {
                    batchByItem.TryGetValue(item.InventoryItemId, out var batch);
                    return new InventoryItemStockViewModel(
                        item.InventoryItemId,
                        item.ItemName,
                        item.CategoryName,
                        item.Unit,
                        batch?.CurrentStock ?? 0m,
                        batch?.UsableStock ?? 0m,
                        item.MinimumStockLevel,
                        item.ReorderLevel);
                })
                .OrderBy(item => item.ItemName)
                .ToList();

            var outOfStockItems = currentStockByItem
                .Where(item => item.CurrentStockQuantity <= 0m)
                .ToList();
            var lowStockItems = currentStockByItem
                .Where(item => item.CurrentStockQuantity > 0m &&
                               item.CurrentStockQuantity <= item.MinimumStockLevel)
                .ToList();
            var reorderRequiredItems = currentStockByItem
                .Where(item => item.CurrentStockQuantity > item.MinimumStockLevel &&
                               item.CurrentStockQuantity <= item.ReorderLevel)
                .ToList();

            var expiryByItem = itemRows.ToDictionary(
                item => item.InventoryItemId,
                item => (item.ItemName, item.CategoryName, item.Unit));
            var expiredStockByItem = batchRows
                .Where(item => item.ExpiredStock > 0m)
                .Select(item => new InventoryExpiryStockViewModel(
                    item.InventoryItemId,
                    expiryByItem[item.InventoryItemId].ItemName,
                    expiryByItem[item.InventoryItemId].CategoryName,
                    expiryByItem[item.InventoryItemId].Unit,
                    item.ExpiredStock))
                .OrderByDescending(item => item.Quantity)
                .ThenBy(item => item.ItemName)
                .ToList();
            var nearExpiryStockByItem = batchRows
                .Where(item => item.NearExpiryStock > 0m)
                .Select(item => new InventoryExpiryStockViewModel(
                    item.InventoryItemId,
                    expiryByItem[item.InventoryItemId].ItemName,
                    expiryByItem[item.InventoryItemId].CategoryName,
                    expiryByItem[item.InventoryItemId].Unit,
                    item.NearExpiryStock))
                .OrderByDescending(item => item.Quantity)
                .ThenBy(item => item.ItemName)
                .ToList();

            var categoryStockByUnit = currentStockByItem
                .GroupBy(item => new { item.CategoryName, item.Unit })
                .Select(group => new InventoryCategoryStockViewModel(
                    group.Key.CategoryName,
                    group.Key.Unit,
                    group.Count(),
                    group.Sum(item => item.CurrentStockQuantity),
                    group.Sum(item => item.UsableStockQuantity)))
                .OrderBy(item => item.CategoryName)
                .ThenBy(item => item.Unit)
                .ToList();

            const string binaryCollation = "Latin1_General_100_BIN2";
            var movementTrends = await _context.StockTransactions
                .AsNoTracking()
                .Where(transaction =>
                    transaction.TransactionDate >= start &&
                    transaction.TransactionDate < endExclusive &&
                    (EF.Functions.Collate(transaction.TransactionType, binaryCollation) == "StockIn" ||
                     EF.Functions.Collate(transaction.TransactionType, binaryCollation) == "StockOut"))
                .GroupBy(transaction => new
                {
                    Date = transaction.TransactionDate.Date,
                    transaction.InventoryItemId,
                    ItemName = transaction.InventoryItem!.ItemName,
                    Unit = transaction.InventoryItem.Unit
                })
                .Select(group => new InventoryMovementTrendViewModel(
                    group.Key.Date,
                    group.Key.InventoryItemId,
                    group.Key.ItemName,
                    group.Key.Unit,
                    group.Sum(transaction =>
                        EF.Functions.Collate(transaction.TransactionType, binaryCollation) == "StockIn"
                            ? transaction.Quantity
                            : 0m),
                    group.Sum(transaction =>
                        EF.Functions.Collate(transaction.TransactionType, binaryCollation) == "StockOut"
                            ? transaction.Quantity
                            : 0m)))
                .OrderBy(item => item.Date)
                .ThenBy(item => item.ItemName)
                .ToListAsync(cancellationToken);

            int unknownTransactionCount = await _context.StockTransactions
                .AsNoTracking()
                .CountAsync(transaction =>
                    transaction.TransactionDate >= start &&
                    transaction.TransactionDate < endExclusive &&
                    EF.Functions.Collate(transaction.TransactionType, binaryCollation) != "StockIn" &&
                    EF.Functions.Collate(transaction.TransactionType, binaryCollation) != "StockOut",
                    cancellationToken);

            var highestMovementInsights = movementTrends
                .SelectMany(item => new[]
                {
                    new InventoryMovementInsightViewModel(
                        item.Date, item.InventoryItemId, item.ItemName, item.Unit, "StockIn", item.StockInQuantity),
                    new InventoryMovementInsightViewModel(
                        item.Date, item.InventoryItemId, item.ItemName, item.Unit, "StockOut", item.StockOutQuantity)
                })
                .Where(item => item.Quantity > 0m)
                .GroupBy(item => new { item.InventoryItemId, item.TransactionType })
                .Select(group => group
                    .OrderByDescending(item => item.Quantity)
                    .ThenBy(item => item.Date)
                    .First())
                .OrderBy(item => item.ItemName)
                .ThenBy(item => item.TransactionType)
                .ToList();

            int activeCategoryCount = await _context.InventoryCategories
                .AsNoTracking()
                .CountAsync(category => category.IsActive, cancellationToken);

            var recommendations = new List<string>();
            if (outOfStockItems.Count > 0)
            {
                recommendations.Add($"Review replenishment for {outOfStockItems.Count:N0} active item(s) at zero or negative current stock.");
            }
            if (lowStockItems.Count > 0)
            {
                recommendations.Add($"Plan stock-in for {lowStockItems.Count:N0} active item(s) at or below their minimum stock level.");
            }
            if (reorderRequiredItems.Count > 0)
            {
                recommendations.Add($"Review reorder timing for {reorderRequiredItems.Count:N0} active item(s) above minimum and at or below reorder level.");
            }
            if (expiredStockByItem.Count > 0)
            {
                recommendations.Add($"Review {expiredStockByItem.Count:N0} item(s) with positive expired stock; expired quantities are excluded from usable stock.");
            }
            if (nearExpiryStockByItem.Count > 0)
            {
                recommendations.Add($"Prioritize review of {nearExpiryStockByItem.Count:N0} item(s) with positive stock expiring within the next 30 days, including today.");
            }
            if (unknownTransactionCount > 0)
            {
                recommendations.Add($"Review {unknownTransactionCount:N0} stock transaction(s) with a type other than exact StockIn or StockOut; they are excluded from movement trends.");
            }
            if (recommendations.Count == 0)
            {
                recommendations.Add("No stock threshold or expiry alerts were found in the current inventory snapshot.");
            }

            return new InventorySummaryViewModel(
                currentStockByItem.Count,
                activeCategoryCount,
                outOfStockItems.Count,
                lowStockItems.Count,
                reorderRequiredItems.Count,
                currentStockByItem,
                outOfStockItems,
                lowStockItems,
                reorderRequiredItems,
                expiredStockByItem,
                nearExpiryStockByItem,
                categoryStockByUnit,
                movementTrends,
                highestMovementInsights,
                unknownTransactionCount,
                recommendations);
        }

        private async Task<BudgetExpenseSummaryViewModel> GetBudgetExpenseSummaryAsync(
            DateTime start,
            DateTime end,
            CancellationToken cancellationToken)
        {
            var expenseSummary = await _expenseManagementService
                .GetExpensePaymentSummaryAsync(start, end, cancellationToken);

            var budgetRows = await _context.Budgets
                .AsNoTracking()
                .Where(item => item.StartDate <= end && item.EndDate >= start)
                .Select(item => new
                {
                    item.BudgetId,
                    item.PeriodType,
                    item.StartDate,
                    item.EndDate,
                    CategoryName = item.ExpenseCategory!.Name
                })
                .OrderBy(item => item.StartDate)
                .ThenBy(item => item.CategoryName)
                .ToListAsync(cancellationToken);

            var budgetSummaries = new List<BudgetFinancialSummaryViewModel>(budgetRows.Count);
            var financialSummaries = await _expenseManagementService
                .GetBudgetFinancialSummariesAsync(
                    budgetRows.Select(budget => budget.BudgetId).ToArray(),
                    cancellationToken);

            foreach (var budget in budgetRows)
            {
                if (!financialSummaries.TryGetValue(budget.BudgetId, out var summary))
                {
                    continue;
                }

                budgetSummaries.Add(new BudgetFinancialSummaryViewModel(
                    budget.BudgetId,
                    budget.CategoryName,
                    budget.PeriodType,
                    budget.StartDate,
                    budget.EndDate,
                    summary.BudgetAmount,
                    summary.CommittedExpense,
                    summary.PaidAmount,
                    summary.OutstandingAmount,
                    summary.RemainingBudget,
                    summary.UtilizationPercentage));
            }

            return new BudgetExpenseSummaryViewModel(
                expenseSummary?.TotalExpenseAmount ?? 0m,
                expenseSummary?.TotalPaid ?? 0m,
                expenseSummary?.OutstandingAmount ?? 0m,
                budgetSummaries);
        }

        private async Task<EmployeeFeedbackSummaryViewModel> GetEmployeeFeedbackSummaryAsync(
            DateTime start,
            DateTime endExclusive,
            CancellationToken cancellationToken)
        {
            var summary = await _context.EmployeeFeedbacks
                .AsNoTracking()
                .Where(item => item.SubmittedAt >= start && item.SubmittedAt < endExclusive)
                .GroupBy(_ => 1)
                .Select(group => new
                {
                    Count = group.Count(),
                    AverageRating = group.Average(item => (decimal)item.Rating),
                    FiveStarCount = group.Count(item => item.Rating == 5)
                })
                .SingleOrDefaultAsync(cancellationToken);

            return new EmployeeFeedbackSummaryViewModel(
                summary?.Count ?? 0,
                summary?.AverageRating ?? 0m,
                summary?.FiveStarCount ?? 0);
        }
    }
}
