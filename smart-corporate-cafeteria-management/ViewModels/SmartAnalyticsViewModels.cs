namespace smart_corporate_cafeteria_management.ViewModels
{
    public sealed record AnalyticsDateRangeViewModel(
        DateTime StartDate,
        DateTime EndDate);

    public sealed record MealDemandSummaryViewModel(
        int DemandPlanDays,
        int ExpectedMeals,
        int ApprovedCollections,
        int? CollectionVariance,
        decimal? AverageDailyExpectedMeals,
        decimal? CollectionRatePercentage,
        IReadOnlyList<DailyMealDemandTrendViewModel> DailyTrends,
        IReadOnlyList<WeeklyMealDemandTrendViewModel> WeeklyTrends,
        MealDemandInsightsViewModel Insights);

    public sealed record DailyMealDemandTrendViewModel(
        DateTime Date,
        int? ExpectedMeals,
        int ApprovedCollections,
        int? CollectionVariance);

    public sealed record WeeklyMealDemandTrendViewModel(
        DateTime WeekStartDate,
        DateTime WeekEndDate,
        int DaysInRange,
        int DemandPlanDays,
        int? ExpectedMeals,
        int ApprovedCollections,
        int? CollectionVariance);

    public sealed record MealDemandDayInsightViewModel(
        DateTime Date,
        int ExpectedMeals,
        int ApprovedCollections,
        int CollectionVariance);

    public sealed record DemandComparisonInsightViewModel(
        bool IsAvailable,
        int? CurrentExpectedMeals,
        int? PreviousExpectedMeals,
        decimal? ChangePercentage,
        string Message);

    public sealed record MealDemandInsightsViewModel(
        MealDemandDayInsightViewModel? PeakDemandDay,
        MealDemandDayInsightViewModel? LowestDemandDay,
        MealDemandDayInsightViewModel? HighestCollectionGapDay,
        DemandComparisonInsightViewModel PeriodComparison,
        string WeeklyDemandTrendMessage,
        IReadOnlyList<string> OperationalRecommendations);

    public sealed record FoodWasteSummaryViewModel(
        int RecordCount,
        decimal PreparedGrams,
        decimal ServedGrams,
        decimal EdibleSurplusGrams,
        decimal UnsafeWasteGrams,
        decimal TotalWasteGrams,
        decimal WastePercentage,
        decimal EdibleSurplusPercentage,
        decimal UnsafeWastePercentage,
        decimal? AverageDailyWasteGrams,
        IReadOnlyList<DailyFoodWasteTrendViewModel> DailyTrends,
        FoodWasteInsightsViewModel Insights);

    public sealed record DailyFoodWasteTrendViewModel(
        DateTime Date,
        int RecordCount,
        decimal PreparedGrams,
        decimal EdibleSurplusGrams,
        decimal UnsafeWasteGrams,
        decimal TotalWasteGrams,
        decimal WastePercentage);

    public sealed record FoodWasteDayInsightViewModel(
        DateTime Date,
        int RecordCount,
        decimal PreparedGrams,
        decimal EdibleSurplusGrams,
        decimal UnsafeWasteGrams,
        decimal TotalWasteGrams,
        decimal WastePercentage);

    public sealed record FoodWastePeriodComparisonViewModel(
        bool IsAvailable,
        decimal CurrentWasteGrams,
        decimal PreviousWasteGrams,
        decimal? ChangePercentage,
        string Message);

    public sealed record FoodWasteInsightsViewModel(
        FoodWasteDayInsightViewModel? HighestWasteDay,
        FoodWasteDayInsightViewModel? LowestWasteDay,
        FoodWastePeriodComparisonViewModel PeriodComparison,
        IReadOnlyList<string> OperationalRecommendations);

    public sealed record ProcurementSummaryViewModel(
        int PurchaseCount,
        int SupplierCount,
        decimal PurchaseAmount,
        decimal? AveragePurchaseValue,
        decimal ConfirmedAllocatedPaidAmount,
        decimal OutstandingPurchaseAmount,
        int FullyPaidPurchaseCount,
        int UnreconciledPaidPaymentCount,
        decimal? PaymentCompletionRatePercentage,
        IReadOnlyList<PurchaseTrendPointViewModel> DailyTrends,
        IReadOnlyList<PurchaseTrendPointViewModel> MonthlyTrends,
        IReadOnlyList<SupplierPurchaseSummaryViewModel> SupplierSummaries,
        IReadOnlyList<PurchasePaymentStatusSummaryViewModel> PaymentStatusDistribution,
        IReadOnlyList<PurchasePaymentModeSummaryViewModel> PaymentModeDistribution,
        ProcurementInsightsViewModel Insights);

    public sealed record PurchaseTrendPointViewModel(
        DateTime PeriodStartDate,
        int PurchaseCount,
        decimal PurchaseAmount);

    public sealed record SupplierPurchaseSummaryViewModel(
        int SupplierId,
        string SupplierName,
        int PurchaseCount,
        decimal PurchaseAmount);

    public sealed record PurchasePaymentStatusSummaryViewModel(
        string Status,
        int PaymentRecordCount);

    public sealed record PurchasePaymentModeSummaryViewModel(
        string PaymentMode,
        int PaymentRecordCount);

    public sealed record ProcurementDayInsightViewModel(
        DateTime Date,
        int PurchaseCount,
        decimal PurchaseAmount);

    public sealed record ProcurementSupplierInsightViewModel(
        string SupplierName,
        int PurchaseCount,
        decimal PurchaseAmount);

    public sealed record ProcurementInsightsViewModel(
        ProcurementDayInsightViewModel? HighestSpendingDay,
        ProcurementSupplierInsightViewModel? HighestSpendingSupplier,
        IReadOnlyList<string> OperationalRecommendations);

    public sealed record InventorySummaryViewModel(
        int ActiveItemCount,
        int ActiveCategoryCount,
        int OutOfStockItemCount,
        int LowStockItemCount,
        int ReorderRequiredItemCount,
        IReadOnlyList<InventoryItemStockViewModel> CurrentStockByItem,
        IReadOnlyList<InventoryItemStockViewModel> OutOfStockItems,
        IReadOnlyList<InventoryItemStockViewModel> LowStockItems,
        IReadOnlyList<InventoryItemStockViewModel> ReorderRequiredItems,
        IReadOnlyList<InventoryExpiryStockViewModel> ExpiredStockByItem,
        IReadOnlyList<InventoryExpiryStockViewModel> NearExpiryStockByItem,
        IReadOnlyList<InventoryCategoryStockViewModel> CategoryStockByUnit,
        IReadOnlyList<InventoryMovementTrendViewModel> MovementTrends,
        IReadOnlyList<InventoryMovementInsightViewModel> HighestMovementInsights,
        int UnknownTransactionCount,
        IReadOnlyList<string> OperationalRecommendations);

    public sealed record InventoryItemStockViewModel(
        int InventoryItemId,
        string ItemName,
        string CategoryName,
        string Unit,
        decimal CurrentStockQuantity,
        decimal UsableStockQuantity,
        decimal MinimumStockLevel,
        decimal ReorderLevel);

    public sealed record InventoryExpiryStockViewModel(
        int InventoryItemId,
        string ItemName,
        string CategoryName,
        string Unit,
        decimal Quantity);

    public sealed record InventoryCategoryStockViewModel(
        string CategoryName,
        string Unit,
        int ItemCount,
        decimal CurrentStockQuantity,
        decimal UsableStockQuantity);

    public sealed record InventoryMovementTrendViewModel(
        DateTime Date,
        int InventoryItemId,
        string ItemName,
        string Unit,
        decimal StockInQuantity,
        decimal StockOutQuantity);

    public sealed record InventoryMovementInsightViewModel(
        DateTime Date,
        int InventoryItemId,
        string ItemName,
        string Unit,
        string TransactionType,
        decimal Quantity);

    public sealed record BudgetFinancialSummaryViewModel(
        int BudgetId,
        string CategoryName,
        string PeriodType,
        DateTime StartDate,
        DateTime EndDate,
        decimal BudgetAmount,
        decimal CommittedExpense,
        decimal PaidAmount,
        decimal OutstandingAmount,
        decimal RemainingBudget,
        decimal UtilizationPercentage)
    {
        public bool? IsActive { get; init; }

        /// <summary>
        /// Payment state derived from valid allocations for expenses matching this budget.
        /// This is not a payment state stored on the Budget entity.
        /// </summary>
        public string MatchingExpensePaymentStatus { get; init; } = "Unknown";

        public decimal OverspendingAmount => Math.Max(-RemainingBudget, 0m);
    }

    public sealed record BudgetExpenseSummaryViewModel(
        decimal CommittedExpense,
        decimal PaidAmount,
        decimal OutstandingAmount,
        IReadOnlyList<BudgetFinancialSummaryViewModel> Budgets)
    {
        public IReadOnlyList<ExpenseCategoryAnalyticsViewModel> ExpenseCategories { get; init; }
            = Array.Empty<ExpenseCategoryAnalyticsViewModel>();

        public IReadOnlyList<ExpenseTrendPointViewModel> DailyCommittedTrends { get; init; }
            = Array.Empty<ExpenseTrendPointViewModel>();

        public IReadOnlyList<ExpenseTrendPointViewModel> MonthlyCommittedTrends { get; init; }
            = Array.Empty<ExpenseTrendPointViewModel>();

        public IReadOnlyList<ExpensePaymentTrendPointViewModel> PaymentDateTrends { get; init; }
            = Array.Empty<ExpensePaymentTrendPointViewModel>();

        public HighestSpendingCategoryInsightViewModel? HighestSpendingCategory { get; init; }

        public ExpenseBudgetInsightsViewModel Insights { get; init; }
            = ExpenseBudgetInsightsViewModel.Empty;
    }

    /// <summary>
    /// Category totals sourced from Expense records and capped valid ExpensePayment allocations.
    /// Grocery Purchase headers/payments are not additional committed expense rows.
    /// </summary>
    public sealed record ExpenseCategoryAnalyticsViewModel(
        string CategoryName,
        string CategoryCode,
        decimal CommittedExpense,
        decimal ValidPaidAllocation,
        decimal OutstandingAmount,
        decimal PercentageOfTotalSpending,
        decimal ExcludedExcessAllocationAmount);

    public sealed record ExpenseTrendPointViewModel(
        DateTime PeriodStartDate,
        string PeriodLabel,
        decimal CommittedAmount);

    /// <summary>
    /// Payment-date trend of valid confirmed ExpensePayment allocations.
    /// It is distinct from committed expense trends, which use ExpenseDate.
    /// </summary>
    public sealed record ExpensePaymentTrendPointViewModel(
        DateTime PeriodStartDate,
        string PeriodLabel,
        decimal ValidConfirmedAllocationAmount,
        int AllocationCount,
        decimal ExcludedExcessAllocationAmount,
        int ExcludedExcessAllocationCount);

    public sealed record HighestSpendingCategoryInsightViewModel(
        string CategoryName,
        decimal CommittedSpendingAmount,
        decimal PercentageOfTotalSpending);

    public sealed record BudgetMetricInsightViewModel(
        int BudgetId,
        string CategoryName,
        string PeriodType,
        DateTime StartDate,
        DateTime EndDate,
        decimal BudgetAmount,
        decimal CommittedAmount,
        decimal RemainingAmount,
        decimal OverspendingAmount,
        decimal UtilizationPercentage,
        bool IsActive,
        string MatchingExpensePaymentStatus);

    public sealed record OutstandingExpenseWarningViewModel(
        string CategoryName,
        int ExpenseCount,
        decimal OutstandingAmount);

    public sealed record ExpenseBudgetInsightsViewModel(
        HighestSpendingCategoryInsightViewModel? HighestSpendingCategory,
        IReadOnlyList<BudgetMetricInsightViewModel> HighUtilizationBudgets,
        IReadOnlyList<BudgetMetricInsightViewModel> OverspentBudgets,
        IReadOnlyList<OutstandingExpenseWarningViewModel> OutstandingExpenseWarnings,
        IReadOnlyList<string> PaymentStatusObservations,
        IReadOnlyList<string> Recommendations)
    {
        public static ExpenseBudgetInsightsViewModel Empty { get; } = new(
            null,
            Array.Empty<BudgetMetricInsightViewModel>(),
            Array.Empty<BudgetMetricInsightViewModel>(),
            Array.Empty<OutstandingExpenseWarningViewModel>(),
            Array.Empty<string>(),
            Array.Empty<string>());
    }

    public sealed record EmployeeFeedbackSummaryViewModel(
        int FeedbackCount,
        decimal AverageRating,
        int FiveStarCount);

    public sealed record DateRangeAnalyticsSummaryViewModel(
        AnalyticsDateRangeViewModel DateRange,
        MealDemandSummaryViewModel MealDemand,
        FoodWasteSummaryViewModel FoodWaste,
        ProcurementSummaryViewModel Procurement,
        InventorySummaryViewModel Inventory,
        BudgetExpenseSummaryViewModel BudgetAndExpenses,
        EmployeeFeedbackSummaryViewModel EmployeeFeedback);
}
