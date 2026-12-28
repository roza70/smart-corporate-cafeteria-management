using System.ComponentModel.DataAnnotations;
using System.Data;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;

namespace smart_corporate_cafeteria_management.Services
{
    public interface IExpenseManagementService
    {
        Task<ExpenseManagementResult> SaveBudgetAsync(
            Budget budget,
            CancellationToken cancellationToken = default);

        Task<ExpenseManagementResult> SaveExpenseAsync(
            Expense expense,
            CancellationToken cancellationToken = default);

        Task<ExpenseManagementResult> VoidExpenseAsync(
            int expenseId,
            string? reason,
            CancellationToken cancellationToken = default);

        Task<ExpenseManagementResult> RecordExpensePaymentAsync(
            ExpensePayment payment,
            CancellationToken cancellationToken = default);

        Task<ExpenseManagementResult> EnsureVerifiedPurchasePaymentAllocationAsync(
            int purchasePaymentId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ValidationResult>> ValidateBudgetAsync(
            Budget budget,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ValidationResult>> ValidateExpenseAsync(
            Expense expense,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ValidationResult>> ValidateExpensePaymentAsync(
            ExpensePayment payment,
            CancellationToken cancellationToken = default);

        Task<BudgetFinancialSummary?> GetBudgetFinancialSummaryAsync(
            int budgetId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyDictionary<int, BudgetFinancialSummary>> GetBudgetFinancialSummariesAsync(
            IReadOnlyCollection<int> budgetIds,
            CancellationToken cancellationToken = default);

        Task<ExpensePaymentSummary?> GetExpensePaymentSummaryAsync(
            int expenseId,
            CancellationToken cancellationToken = default);

        Task<ExpensePaymentSummary> GetExpensePaymentSummaryAsync(
            DateTime startDate,
            DateTime endDate,
            CancellationToken cancellationToken = default);

        Task<GroceryPurchasePaymentSummary> GetGroceryPurchasePaymentSummaryAsync(
            DateTime startDate,
            DateTime endDate,
            CancellationToken cancellationToken = default);
    }

    public sealed record BudgetFinancialSummary(
        decimal BudgetAmount,
        decimal CommittedExpense,
        decimal PaidAmount,
        decimal OutstandingAmount,
        decimal RemainingBudget,
        decimal UtilizationPercentage);

    public sealed record ExpensePaymentSummary(
        decimal TotalExpenseAmount,
        decimal TotalPaid,
        decimal OutstandingAmount,
        string PaymentStatus);

    public sealed record GroceryPurchasePaymentSummary(
        decimal ConfirmedAllocatedPaidAmount,
        decimal OutstandingPurchaseAmount,
        int FullyPaidPurchaseCount,
        int AllocatedPurchaseCount,
        int ValidAllocationCount);

    public sealed class ExpenseManagementResult
    {
        private ExpenseManagementResult(
            bool succeeded,
            int? entityId,
            IReadOnlyList<ValidationResult> errors)
        {
            Succeeded = succeeded;
            EntityId = entityId;
            Errors = errors;
        }

        public bool Succeeded { get; }

        public int? EntityId { get; }

        public IReadOnlyList<ValidationResult> Errors { get; }

        public static ExpenseManagementResult Success(int entityId) =>
            new(true, entityId, Array.Empty<ValidationResult>());

        public static ExpenseManagementResult Invalid(
            IReadOnlyList<ValidationResult> errors) =>
            new(false, null, errors);
    }

    public sealed class ExpenseManagementService : IExpenseManagementService
    {
        private const string GroceryCategoryCode = "GROCERY";
        private const string VerifiedPurchasePaymentStatus = "Paid";

        private readonly CafeteriaDbContext _context;

        public ExpenseManagementService(CafeteriaDbContext context)
        {
            _context = context;
        }

        public async Task<BudgetFinancialSummary?> GetBudgetFinancialSummaryAsync(
            int budgetId,
            CancellationToken cancellationToken = default)
        {
            var summaries = await GetBudgetFinancialSummariesAsync(
                new[] { budgetId },
                cancellationToken);

            return summaries.TryGetValue(budgetId, out var summary)
                ? summary
                : null;
        }

        public async Task<IReadOnlyDictionary<int, BudgetFinancialSummary>>
            GetBudgetFinancialSummariesAsync(
                IReadOnlyCollection<int> budgetIds,
                CancellationToken cancellationToken = default)
        {
            if (budgetIds.Count == 0)
            {
                return new Dictionary<int, BudgetFinancialSummary>();
            }

            var budgets = await _context.Budgets
                .AsNoTracking()
                .Where(item => budgetIds.Contains(item.BudgetId))
                .Select(item => new
                {
                    item.BudgetId,
                    item.Amount,
                    item.ExpenseCategoryId,
                    item.StartDate,
                    item.EndDate
                })
                .ToListAsync(cancellationToken);

            var committedTotals = await _context.Budgets
                .AsNoTracking()
                .Where(budget => budgetIds.Contains(budget.BudgetId))
                .Select(budget => new
                {
                    budget.BudgetId,
                    Amount = _context.Expenses
                        .Where(expense =>
                            !expense.IsVoided &&
                            expense.ExpenseCategoryId == budget.ExpenseCategoryId &&
                            expense.ExpenseDate >= budget.StartDate &&
                            expense.ExpenseDate <= budget.EndDate)
                        .Select(expense => (decimal?)expense.Amount)
                        .Sum() ?? 0m
                })
                .ToDictionaryAsync(item => item.BudgetId, item => item.Amount, cancellationToken);

            var paidTotals = await _context.Budgets
                .AsNoTracking()
                .Where(budget => budgetIds.Contains(budget.BudgetId))
                .Select(budget => new
                {
                    budget.BudgetId,
                    Amount = ValidExpensePaymentAllocations()
                        .Where(payment =>
                            !payment.Expense!.IsVoided &&
                            payment.Expense.ExpenseCategoryId == budget.ExpenseCategoryId &&
                            payment.Expense.ExpenseDate >= budget.StartDate &&
                            payment.Expense.ExpenseDate <= budget.EndDate)
                        .Select(payment => (decimal?)payment.Amount)
                        .Sum() ?? 0m
                })
                .ToDictionaryAsync(item => item.BudgetId, item => item.Amount, cancellationToken);

            var summaries = new Dictionary<int, BudgetFinancialSummary>(budgets.Count);
            foreach (var budget in budgets)
            {
                decimal committedExpense = committedTotals.GetValueOrDefault(budget.BudgetId);
                decimal paidAmount = paidTotals.GetValueOrDefault(budget.BudgetId);
                summaries[budget.BudgetId] = new BudgetFinancialSummary(
                    budget.Amount,
                    committedExpense,
                    paidAmount,
                    Math.Max(committedExpense - paidAmount, 0m),
                    budget.Amount - committedExpense,
                    budget.Amount == 0m
                        ? 0m
                        : committedExpense / budget.Amount * 100m);
            }

            return summaries;
        }

        public async Task<ExpensePaymentSummary?> GetExpensePaymentSummaryAsync(
            int expenseId,
            CancellationToken cancellationToken = default)
        {
            decimal? totalExpenseAmount = await _context.Expenses
                .AsNoTracking()
                .Where(expense => expense.ExpenseId == expenseId)
                .Select(expense => (decimal?)expense.Amount)
                .SingleOrDefaultAsync(cancellationToken);

            if (!totalExpenseAmount.HasValue)
            {
                return null;
            }

            decimal totalPaid = await ValidExpensePaymentAllocations()
                .Where(payment => payment.ExpenseId == expenseId)
                .Select(payment => (decimal?)payment.Amount)
                .SumAsync(cancellationToken) ?? 0m;

            decimal outstandingAmount = Math.Max(totalExpenseAmount.Value - totalPaid, 0m);
            string paymentStatus = totalPaid <= 0m
                ? "Unpaid"
                : totalPaid >= totalExpenseAmount.Value
                    ? "Paid"
                    : "Partially Paid";

            return new ExpensePaymentSummary(
                totalExpenseAmount.Value,
                totalPaid,
                outstandingAmount,
                paymentStatus);
        }

        public async Task<ExpensePaymentSummary> GetExpensePaymentSummaryAsync(
            DateTime startDate,
            DateTime endDate,
            CancellationToken cancellationToken = default)
        {
            DateTime start = startDate.Date;
            DateTime endExclusive = endDate.Date.AddDays(1);
            if (endExclusive <= start)
            {
                throw new ArgumentException(
                    "The expense summary end date must be on or after the start date.",
                    nameof(endDate));
            }

            decimal totalExpenseAmount = await _context.Expenses
                .AsNoTracking()
                .Where(expense =>
                    !expense.IsVoided &&
                    expense.ExpenseDate >= start &&
                    expense.ExpenseDate < endExclusive)
                .Select(expense => (decimal?)expense.Amount)
                .SumAsync(cancellationToken) ?? 0m;

            decimal totalPaid = await ValidExpensePaymentAllocations()
                .Where(payment =>
                    !payment.Expense!.IsVoided &&
                    payment.Expense.ExpenseDate >= start &&
                    payment.Expense.ExpenseDate < endExclusive)
                .Select(payment => (decimal?)payment.Amount)
                .SumAsync(cancellationToken) ?? 0m;

            decimal outstandingAmount = Math.Max(totalExpenseAmount - totalPaid, 0m);
            string paymentStatus = totalPaid <= 0m
                ? "Unpaid"
                : totalPaid >= totalExpenseAmount
                    ? "Paid"
                    : "Partially Paid";

            return new ExpensePaymentSummary(
                totalExpenseAmount,
                totalPaid,
                outstandingAmount,
                paymentStatus);
        }

        public async Task<GroceryPurchasePaymentSummary>
            GetGroceryPurchasePaymentSummaryAsync(
                DateTime startDate,
                DateTime endDate,
                CancellationToken cancellationToken = default)
        {
            DateTime start = startDate.Date;
            DateTime endExclusive = endDate.Date.AddDays(1);
            if (endExclusive <= start)
            {
                throw new ArgumentException(
                    "The grocery purchase summary end date must be on or after the start date.",
                    nameof(endDate));
            }

            decimal totalPurchaseValue = await _context.GroceryPurchases
                .AsNoTracking()
                .Where(purchase =>
                    purchase.PurchaseDate >= start &&
                    purchase.PurchaseDate < endExclusive)
                .Select(purchase => (decimal?)purchase.TotalAmount)
                .SumAsync(cancellationToken) ?? 0m;

            var allocationsByPurchase = await ValidExpensePaymentAllocations()
                .Where(payment =>
                    payment.PurchasePayment!.GroceryPurchase!.PurchaseDate >= start &&
                    payment.PurchasePayment.GroceryPurchase.PurchaseDate < endExclusive)
                .GroupBy(payment => payment.PurchasePayment!.PurchaseId)
                .Select(group => new
                {
                    PurchaseId = group.Key,
                    PurchaseAmount = group.Max(payment => payment.Expense!.Amount),
                    AllocatedAmount = group.Sum(payment => payment.Amount),
                    AllocationCount = group.Count()
                })
                .ToListAsync(cancellationToken);

            decimal confirmedAllocatedPaidAmount = allocationsByPurchase
                .Sum(item => Math.Min(item.AllocatedAmount, item.PurchaseAmount));
            int fullyPaidPurchaseCount = allocationsByPurchase
                .Count(item => item.AllocatedAmount >= item.PurchaseAmount);
            int validAllocationCount = allocationsByPurchase
                .Sum(item => item.AllocationCount);

            return new GroceryPurchasePaymentSummary(
                confirmedAllocatedPaidAmount,
                Math.Max(totalPurchaseValue - confirmedAllocatedPaidAmount, 0m),
                fullyPaidPurchaseCount,
                allocationsByPurchase.Count,
                validAllocationCount);
        }

        private IQueryable<ExpensePayment> ValidExpensePaymentAllocations() =>
            _context.ExpensePayments
                .AsNoTracking()
                .Where(payment =>
                    payment.Amount > 0m &&
                    ((payment.PurchasePaymentId == null &&
                      payment.Expense!.SourceType == "Manual") ||
                     (payment.PurchasePaymentId != null &&
                      payment.Expense!.SourceType == "GroceryPurchase" &&
                      payment.Expense.GroceryPurchaseId == payment.PurchasePayment!.PurchaseId &&
                      payment.Expense.Amount == payment.PurchasePayment.Amount &&
                      payment.Expense.ExpenseCategory!.Code == GroceryCategoryCode &&
                      payment.Amount == payment.PurchasePayment.Amount &&
                      payment.PurchasePayment.Status == VerifiedPurchasePaymentStatus &&
                      payment.PurchasePayment.PaymentMethod == "SSLCommerz" &&
                      payment.PurchasePayment.PaymentDate.HasValue &&
                      payment.PaymentDate == payment.PurchasePayment.PaymentDate.Value.Date &&
                      payment.PaymentMethod == "SSLCommerz" &&
                      payment.RecordedByUserId == payment.PurchasePayment.InitiatedByUserId)));

        public async Task<IReadOnlyList<ValidationResult>> ValidateBudgetAsync(
            Budget budget,
            CancellationToken cancellationToken = default)
        {
            var errors = ValidateAnnotations(budget);

            bool categoryExists = await _context.ExpenseCategories
                .AsNoTracking()
                .AnyAsync(c => c.ExpenseCategoryId == budget.ExpenseCategoryId,
                    cancellationToken);

            if (!categoryExists)
            {
                AddError(errors, "Select a valid expense category.", nameof(Budget.ExpenseCategoryId));
                return errors;
            }

            var sameCategoryAndPeriod = _context.Budgets
                .AsNoTracking()
                .Where(existing =>
                    existing.ExpenseCategoryId == budget.ExpenseCategoryId &&
                    existing.PeriodType == budget.PeriodType &&
                    existing.BudgetId != budget.BudgetId);
            DateTime startDate = budget.StartDate.Date;
            DateTime endDate = budget.EndDate.Date;

            bool duplicateStartDate = await sameCategoryAndPeriod
                .AnyAsync(existing => existing.StartDate == startDate,
                    cancellationToken);

            if (duplicateStartDate)
            {
                AddError(errors,
                    "A budget already exists for this category, period type, and start date.",
                    nameof(Budget.StartDate));
            }

            if (budget.IsActive && budget.PeriodType is ("Monthly" or "Yearly"))
            {
                bool overlaps = await sameCategoryAndPeriod
                    .AnyAsync(existing =>
                        existing.IsActive &&
                        existing.StartDate <= endDate &&
                        existing.EndDate >= startDate,
                        cancellationToken);

                if (overlaps)
                {
                    AddError(errors,
                        "An active budget for this category and period type overlaps these dates.",
                        nameof(Budget.StartDate), nameof(Budget.EndDate));
                }
            }

            return errors;
        }

        public async Task<ExpenseManagementResult> SaveBudgetAsync(
            Budget budget,
            CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

            Budget? existing = null;
            if (budget.BudgetId != 0)
            {
                existing = await _context.Budgets
                    .FirstOrDefaultAsync(b => b.BudgetId == budget.BudgetId,
                        cancellationToken);

                if (existing is null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return Invalid("Budget was not found.", nameof(Budget.BudgetId));
                }
            }

            var errors = await ValidateBudgetAsync(budget, cancellationToken);
            if (errors.Count > 0)
            {
                await transaction.RollbackAsync(cancellationToken);
                return ExpenseManagementResult.Invalid(errors);
            }

            if (existing is null)
            {
                budget.StartDate = budget.StartDate.Date;
                budget.EndDate = budget.EndDate.Date;
                budget.CreatedAt = DateTime.UtcNow;

                _context.Budgets.Add(budget);
                existing = budget;
            }
            else
            {
                existing.ExpenseCategoryId = budget.ExpenseCategoryId;
                existing.PeriodType = budget.PeriodType;
                existing.Amount = budget.Amount;
                existing.StartDate = budget.StartDate.Date;
                existing.EndDate = budget.EndDate.Date;
                existing.IsActive = budget.IsActive;
                existing.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ExpenseManagementResult.Success(existing.BudgetId);
        }

        public async Task<IReadOnlyList<ValidationResult>> ValidateExpenseAsync(
            Expense expense,
            CancellationToken cancellationToken = default)
        {
            var errors = ValidateAnnotations(expense);

            var category = await _context.ExpenseCategories
                .AsNoTracking()
                .Where(c => c.ExpenseCategoryId == expense.ExpenseCategoryId)
                .Select(c => new { c.ExpenseCategoryId, c.Code })
                .FirstOrDefaultAsync(cancellationToken);

            if (category is null)
            {
                AddError(errors, "Select a valid expense category.", nameof(Expense.ExpenseCategoryId));
            }

            if (expense.ExpenseId != 0)
            {
                var existingAllocations = await _context.ExpensePayments
                    .AsNoTracking()
                    .Where(payment => payment.ExpenseId == expense.ExpenseId)
                    .Select(payment => payment.Amount)
                    .ToListAsync(cancellationToken);

                if (existingAllocations.Sum() > expense.Amount)
                {
                    AddError(errors,
                        "Expense amount cannot be reduced below its confirmed payment allocations.",
                        nameof(Expense.Amount));
                }
            }

            if (expense.SourceType == "Manual")
            {
                if (expense.GroceryPurchaseId.HasValue)
                {
                    AddError(errors,
                        "Manual expenses cannot reference a grocery purchase.",
                        nameof(Expense.GroceryPurchaseId));
                }

                return errors;
            }

            if (expense.SourceType != "GroceryPurchase" || !expense.GroceryPurchaseId.HasValue)
            {
                return errors;
            }

            if (category is not null && !string.Equals(
                    category.Code, GroceryCategoryCode, StringComparison.Ordinal))
            {
                AddError(errors,
                    "A grocery purchase expense must use the Grocery category.",
                    nameof(Expense.ExpenseCategoryId));
            }

            var purchase = await _context.GroceryPurchases
                .AsNoTracking()
                .Where(p => p.PurchaseId == expense.GroceryPurchaseId.Value)
                .Select(p => new { p.PurchaseId, p.TotalAmount, p.SupplierId, p.PurchaseDate })
                .FirstOrDefaultAsync(cancellationToken);

            if (purchase is null)
            {
                AddError(errors,
                    "The selected grocery purchase does not exist.",
                    nameof(Expense.GroceryPurchaseId));
                return errors;
            }

            if (expense.Amount != purchase.TotalAmount)
            {
                AddError(errors,
                    "Expense amount must match the grocery purchase total.",
                    nameof(Expense.Amount));
            }

            if (expense.SupplierId != purchase.SupplierId)
            {
                AddError(errors,
                    "Expense supplier must match the grocery purchase supplier.",
                    nameof(Expense.SupplierId));
            }

            if (expense.ExpenseDate.Date != purchase.PurchaseDate.Date)
            {
                AddError(errors,
                    "Expense date must match the grocery purchase date.",
                    nameof(Expense.ExpenseDate));
            }

            bool duplicatePurchaseExpense = await _context.Expenses
                .AsNoTracking()
                .AnyAsync(existing =>
                    existing.GroceryPurchaseId == purchase.PurchaseId &&
                    existing.ExpenseId != expense.ExpenseId,
                    cancellationToken);

            if (duplicatePurchaseExpense)
            {
                AddError(errors,
                    "This grocery purchase already has a linked expense.",
                    nameof(Expense.GroceryPurchaseId));
            }

            return errors;
        }

        public async Task<ExpenseManagementResult> SaveExpenseAsync(
            Expense expense,
            CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

            Expense? existing = null;
            if (expense.ExpenseId != 0)
            {
                existing = await _context.Expenses
                    .FirstOrDefaultAsync(e => e.ExpenseId == expense.ExpenseId,
                        cancellationToken);

                if (existing is null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return Invalid("Expense was not found.", nameof(Expense.ExpenseId));
                }

                bool hasPaymentAllocations = await _context.ExpensePayments
                    .AnyAsync(payment => payment.ExpenseId == expense.ExpenseId,
                        cancellationToken);

                if (hasPaymentAllocations)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return Invalid(
                        "An expense with payment allocations cannot be edited.",
                        nameof(Expense.ExpenseId));
                }
            }

            var errors = await ValidateExpenseAsync(expense, cancellationToken);
            if (errors.Count > 0)
            {
                await transaction.RollbackAsync(cancellationToken);
                return ExpenseManagementResult.Invalid(errors);
            }

            if (existing is null)
            {
                expense.ExpenseDate = expense.ExpenseDate.Date;
                expense.CreatedAt = DateTime.UtcNow;

                _context.Expenses.Add(expense);
                existing = expense;
            }
            else
            {
                existing.Title = expense.Title;
                existing.ExpenseCategoryId = expense.ExpenseCategoryId;
                existing.Amount = expense.Amount;
                existing.ExpenseDate = expense.ExpenseDate.Date;
                existing.Description = expense.Description;
                existing.SupplierId = expense.SupplierId;
                existing.ReceiptPath = expense.ReceiptPath;
                existing.SourceType = expense.SourceType;
                existing.GroceryPurchaseId = expense.GroceryPurchaseId;
                existing.IsVoided = expense.IsVoided;
                existing.VoidedAt = expense.VoidedAt;
                existing.VoidReason = expense.VoidReason;
                existing.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ExpenseManagementResult.Success(existing.ExpenseId);
        }

        public async Task<ExpenseManagementResult> VoidExpenseAsync(
            int expenseId,
            string? reason,
            CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

            var expense = await _context.Expenses
                .SingleOrDefaultAsync(item => item.ExpenseId == expenseId,
                    cancellationToken);

            if (expense is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return Invalid("Expense was not found.", nameof(Expense.ExpenseId));
            }

            if (expense.IsVoided)
            {
                await transaction.RollbackAsync(cancellationToken);
                return Invalid("This expense has already been voided.", nameof(Expense.IsVoided));
            }

            if (string.IsNullOrWhiteSpace(reason))
            {
                await transaction.RollbackAsync(cancellationToken);
                return Invalid("A non-empty void reason is required.", nameof(Expense.VoidReason));
            }

            string normalizedReason = reason.Trim();
            if (normalizedReason.Length > 500)
            {
                await transaction.RollbackAsync(cancellationToken);
                return Invalid("Void reason cannot exceed 500 characters.", nameof(Expense.VoidReason));
            }

            if (expense.SourceType == "GroceryPurchase")
            {
                await transaction.RollbackAsync(cancellationToken);
                return Invalid(
                    "Grocery Purchase expenses cannot be voided independently. The purchase and inventory records require a coordinated cancellation workflow.",
                    nameof(Expense.SourceType));
            }

            bool hasPaymentAllocations = await _context.ExpensePayments
                .AnyAsync(payment => payment.ExpenseId == expenseId,
                    cancellationToken);

            if (hasPaymentAllocations)
            {
                await transaction.RollbackAsync(cancellationToken);
                return Invalid(
                    "An expense with payment allocations cannot be voided.",
                    nameof(Expense.ExpenseId));
            }

            DateTime now = DateTime.UtcNow;
            expense.IsVoided = true;
            expense.VoidedAt = now;
            expense.VoidReason = normalizedReason;
            expense.UpdatedAt = now;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ExpenseManagementResult.Success(expense.ExpenseId);
        }

        public async Task<IReadOnlyList<ValidationResult>> ValidateExpensePaymentAsync(
            ExpensePayment payment,
            CancellationToken cancellationToken = default)
        {
            var errors = ValidateAnnotations(payment);

            if (payment.Amount <= 0)
            {
                AddError(errors, "Payment amount must be greater than zero.", nameof(ExpensePayment.Amount));
            }
            else if (decimal.Round(payment.Amount, 2) != payment.Amount)
            {
                AddError(errors,
                    "Payment amount cannot have more than two decimal places.",
                    nameof(ExpensePayment.Amount));
            }

            var expense = await _context.Expenses
                .AsNoTracking()
                .Where(e => e.ExpenseId == payment.ExpenseId)
                .Select(e => new
                {
                    e.ExpenseId,
                    e.Amount,
                    e.IsVoided,
                    e.SourceType,
                    e.GroceryPurchaseId
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (expense is null)
            {
                AddError(errors, "The selected expense does not exist.", nameof(ExpensePayment.ExpenseId));
                return errors;
            }

            if (expense.IsVoided)
            {
                AddError(errors, "Payments cannot be recorded against a voided expense.", nameof(ExpensePayment.ExpenseId));
                return errors;
            }

            if (expense.SourceType == "GroceryPurchase" &&
                !payment.PurchasePaymentId.HasValue)
            {
                AddError(errors,
                    "Grocery purchase expenses require a verified purchase payment allocation.",
                    nameof(ExpensePayment.PurchasePaymentId));
            }

            var allocationAmounts = await _context.ExpensePayments
                .AsNoTracking()
                .Where(existing =>
                    existing.ExpenseId == expense.ExpenseId &&
                    existing.ExpensePaymentId != payment.ExpensePaymentId)
                .Select(existing => existing.Amount)
                .ToListAsync(cancellationToken);

            decimal alreadyAllocated = allocationAmounts.Sum();
            if (alreadyAllocated + payment.Amount > expense.Amount)
            {
                AddError(errors,
                    "Payment allocations cannot exceed the expense amount.",
                    nameof(ExpensePayment.Amount));
            }

            if (!payment.PurchasePaymentId.HasValue)
            {
                return errors;
            }

            var purchasePayment = await _context.PurchasePayments
                .AsNoTracking()
                .Where(p => p.PurchasePaymentId == payment.PurchasePaymentId.Value)
                .Select(p => new { p.PurchasePaymentId, p.PurchaseId, p.Amount, p.Status })
                .FirstOrDefaultAsync(cancellationToken);

            if (purchasePayment is null)
            {
                AddError(errors,
                    "The selected purchase payment does not exist.",
                    nameof(ExpensePayment.PurchasePaymentId));
                return errors;
            }

            if (!string.Equals(
                    purchasePayment.Status,
                    VerifiedPurchasePaymentStatus,
                    StringComparison.Ordinal))
            {
                AddError(errors,
                    "Only verified successful purchase payments can be allocated.",
                    nameof(ExpensePayment.PurchasePaymentId));
            }

            if (expense.SourceType != "GroceryPurchase" ||
                expense.GroceryPurchaseId != purchasePayment.PurchaseId)
            {
                AddError(errors,
                    "Purchase payment must belong to the grocery purchase linked to this expense.",
                    nameof(ExpensePayment.PurchasePaymentId));
            }

            if (payment.Amount != purchasePayment.Amount)
            {
                AddError(errors,
                    "Payment allocation amount must match the verified purchase payment amount.",
                    nameof(ExpensePayment.Amount));
            }

            bool duplicateLink = await _context.ExpensePayments
                .AsNoTracking()
                .AnyAsync(existing =>
                    existing.PurchasePaymentId == purchasePayment.PurchasePaymentId &&
                    existing.ExpensePaymentId != payment.ExpensePaymentId,
                    cancellationToken);

            if (duplicateLink)
            {
                AddError(errors,
                    "This purchase payment is already linked to an expense payment.",
                    nameof(ExpensePayment.PurchasePaymentId));
            }

            return errors;
        }

        public async Task<ExpenseManagementResult> RecordExpensePaymentAsync(
            ExpensePayment payment,
            CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

            if (payment.ExpensePaymentId != 0)
            {
                await transaction.RollbackAsync(cancellationToken);
                return Invalid(
                    "Expense payment allocations are append-only.",
                    nameof(ExpensePayment.ExpensePaymentId));
            }

            var errors = await ValidateExpensePaymentAsync(payment, cancellationToken);
            if (errors.Count > 0)
            {
                await transaction.RollbackAsync(cancellationToken);
                return ExpenseManagementResult.Invalid(errors);
            }

            payment.CreatedAt = DateTime.UtcNow;
            payment.PaymentDate = payment.PaymentDate.Date;

            _context.ExpensePayments.Add(payment);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ExpenseManagementResult.Success(payment.ExpensePaymentId);
        }

        public async Task<ExpenseManagementResult> EnsureVerifiedPurchasePaymentAllocationAsync(
            int purchasePaymentId,
            CancellationToken cancellationToken = default)
        {
            Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? ownedTransaction = null;
            if (_context.Database.CurrentTransaction is null)
            {
                ownedTransaction = await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);
            }

            async Task<ExpenseManagementResult> RejectAsync(
                string message,
                string member)
            {
                if (ownedTransaction is not null)
                {
                    await ownedTransaction.RollbackAsync(cancellationToken);
                }

                return Invalid(message, member);
            }

            try
            {
                var purchasePayment = await _context.PurchasePayments
                    .FromSqlInterpolated(
                        $"SELECT * FROM [dbo].[PurchasePayment] WITH (UPDLOCK, ROWLOCK) WHERE [PurchasePaymentId] = {purchasePaymentId}")
                    .FirstOrDefaultAsync(cancellationToken);

                if (purchasePayment is null)
                {
                    return await RejectAsync(
                        "The purchase payment was not found.",
                        nameof(ExpensePayment.PurchasePaymentId));
                }

                if (!string.Equals(
                        purchasePayment.Status,
                        VerifiedPurchasePaymentStatus,
                        StringComparison.Ordinal) ||
                    !string.Equals(
                        purchasePayment.PaymentMethod,
                        "SSLCommerz",
                        StringComparison.Ordinal))
                {
                    return await RejectAsync(
                        "Only verified paid SSLCommerz payments can be allocated.",
                        nameof(ExpensePayment.PurchasePaymentId));
                }

                if (!purchasePayment.PaymentDate.HasValue ||
                    purchasePayment.Amount <= 0 ||
                    decimal.Round(purchasePayment.Amount, 2) != purchasePayment.Amount)
                {
                    return await RejectAsync(
                        "The verified purchase payment is missing valid date or amount data.",
                        nameof(ExpensePayment.Amount));
                }

                bool initiatingUserExists = await _context.Users
                    .AnyAsync(
                        user => user.Id == purchasePayment.InitiatedByUserId,
                        cancellationToken);

                if (!initiatingUserExists)
                {
                    return await RejectAsync(
                        "The purchase payment initiator is not a valid user.",
                        nameof(ExpensePayment.RecordedByUserId));
                }

                var expense = await _context.Expenses
                    .Include(candidate => candidate.ExpenseCategory)
                    .SingleOrDefaultAsync(
                        candidate => candidate.GroceryPurchaseId == purchasePayment.PurchaseId,
                        cancellationToken);

                if (expense is null ||
                    expense.SourceType != "GroceryPurchase" ||
                    expense.IsVoided ||
                    expense.ExpenseCategory?.Code != GroceryCategoryCode ||
                    expense.Amount != purchasePayment.Amount)
                {
                    return await RejectAsync(
                        "A matching, non-voided Grocery expense for this purchase payment was not found.",
                        nameof(ExpensePayment.ExpenseId));
                }

                string reference = !string.IsNullOrWhiteSpace(
                        purchasePayment.GatewayTransactionId)
                    ? purchasePayment.GatewayTransactionId
                    : purchasePayment.MerchantTransactionId;
                DateTime paymentDate = purchasePayment.PaymentDate.Value.Date;

                var existingAllocation = await _context.ExpensePayments
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        allocation => allocation.PurchasePaymentId == purchasePaymentId,
                        cancellationToken);

                if (existingAllocation is not null)
                {
                    bool matches =
                        existingAllocation.ExpenseId == expense.ExpenseId &&
                        existingAllocation.Amount == purchasePayment.Amount &&
                        existingAllocation.PaymentDate.Date == paymentDate &&
                        string.Equals(
                            existingAllocation.PaymentMethod,
                            "SSLCommerz",
                            StringComparison.Ordinal) &&
                        string.Equals(
                            existingAllocation.Reference,
                            reference,
                            StringComparison.Ordinal) &&
                        existingAllocation.RecordedByUserId ==
                            purchasePayment.InitiatedByUserId;

                    if (!matches)
                    {
                        return await RejectAsync(
                            "An ExpensePayment already exists for this purchase payment with conflicting values.",
                            nameof(ExpensePayment.PurchasePaymentId));
                    }

                    if (ownedTransaction is not null)
                    {
                        await ownedTransaction.CommitAsync(cancellationToken);
                    }

                    return ExpenseManagementResult.Success(
                        existingAllocation.ExpensePaymentId);
                }

                decimal alreadyAllocated = await _context.ExpensePayments
                    .Where(allocation => allocation.ExpenseId == expense.ExpenseId)
                    .Select(allocation => (decimal?)allocation.Amount)
                    .SumAsync(cancellationToken) ?? 0m;

                if (alreadyAllocated + purchasePayment.Amount > expense.Amount)
                {
                    return await RejectAsync(
                        "Payment allocations cannot exceed the expense amount.",
                        nameof(ExpensePayment.Amount));
                }

                var expensePayment = new ExpensePayment
                {
                    ExpenseId = expense.ExpenseId,
                    Amount = purchasePayment.Amount,
                    PaymentDate = paymentDate,
                    PaymentMethod = "SSLCommerz",
                    Reference = reference,
                    PurchasePaymentId = purchasePayment.PurchasePaymentId,
                    RecordedByUserId = purchasePayment.InitiatedByUserId,
                    CreatedAt = DateTime.UtcNow
                };

                _context.ExpensePayments.Add(expensePayment);
                await _context.SaveChangesAsync(cancellationToken);

                if (ownedTransaction is not null)
                {
                    await ownedTransaction.CommitAsync(cancellationToken);
                }

                return ExpenseManagementResult.Success(expensePayment.ExpensePaymentId);
            }
            catch
            {
                if (ownedTransaction is not null)
                {
                    await ownedTransaction.RollbackAsync(cancellationToken);
                }

                throw;
            }
            finally
            {
                if (ownedTransaction is not null)
                {
                    await ownedTransaction.DisposeAsync();
                }
            }
        }

        private static List<ValidationResult> ValidateAnnotations(object model)
        {
            var errors = new List<ValidationResult>();
            Validator.TryValidateObject(
                model,
                new ValidationContext(model),
                errors,
                validateAllProperties: true);
            return errors;
        }

        private static void AddError(
            ICollection<ValidationResult> errors,
            string message,
            params string[] members)
        {
            errors.Add(new ValidationResult(message, members));
        }

        private static ExpenseManagementResult Invalid(string message, string member) =>
            ExpenseManagementResult.Invalid(
                new[] { new ValidationResult(message, new[] { member }) });
    }
}
