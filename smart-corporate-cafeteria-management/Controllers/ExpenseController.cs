using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.Services;
using smart_corporate_cafeteria_management.ViewModels;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Procurement Staff")]
    public class ExpenseController : Controller
    {
        private readonly CafeteriaDbContext _context;
        private readonly IExpenseManagementService _expenseManagementService;

        public ExpenseController(
            CafeteriaDbContext context,
            IExpenseManagementService expenseManagementService)
        {
            _context = context;
            _expenseManagementService = expenseManagementService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? searchTitle,
            int? categoryId,
            DateTime? dateFrom,
            DateTime? dateTo,
            string? sourceType,
            string? paymentStatus,
            CancellationToken cancellationToken)
        {
            var expenses = _context.Expenses.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTitle))
            {
                expenses = expenses.Where(expense =>
                    expense.Title.Contains(searchTitle.Trim()));
            }

            if (categoryId.HasValue)
            {
                expenses = expenses.Where(expense =>
                    expense.ExpenseCategoryId == categoryId.Value);
            }

            if (dateFrom.HasValue)
            {
                DateTime start = dateFrom.Value.Date;
                expenses = expenses.Where(expense => expense.ExpenseDate >= start);
            }

            if (dateTo.HasValue)
            {
                DateTime endDate = dateTo.Value.Date;
                expenses = expenses.Where(expense => expense.ExpenseDate <= endDate);
            }

            if (sourceType is "Manual" or "GroceryPurchase")
            {
                expenses = expenses.Where(expense =>
                    expense.SourceType == sourceType);
            }

            if (paymentStatus == "Paid")
            {
                expenses = expenses.Where(expense =>
                    expense.Payments.Sum(payment => (decimal?)payment.Amount) >=
                    expense.Amount);
            }
            else if (paymentStatus == "Partially Paid")
            {
                expenses = expenses.Where(expense =>
                    expense.Payments.Sum(payment => (decimal?)payment.Amount) > 0 &&
                    expense.Payments.Sum(payment => (decimal?)payment.Amount) <
                    expense.Amount);
            }
            else if (paymentStatus == "Unpaid")
            {
                expenses = expenses.Where(expense =>
                    expense.Payments.Sum(payment => (decimal?)payment.Amount) == null ||
                    expense.Payments.Sum(payment => (decimal?)payment.Amount) == 0);
            }

            var categories = await _context.ExpenseCategories
                .AsNoTracking()
                .Where(category => category.IsActive)
                .OrderBy(category => category.Name)
                .Select(category => new SelectListItem
                {
                    Value = category.ExpenseCategoryId.ToString(),
                    Text = category.Name
                })
                .ToListAsync(cancellationToken);

            var rows = await expenses
                .OrderByDescending(expense => expense.ExpenseDate)
                .ThenByDescending(expense => expense.ExpenseId)
                .Select(expense => new ExpenseListItemViewModel
                {
                    ExpenseId = expense.ExpenseId,
                    Title = expense.Title,
                    CategoryName = expense.ExpenseCategory!.Name,
                    Amount = expense.Amount,
                    ExpenseDate = expense.ExpenseDate,
                    SupplierName = expense.Supplier == null
                        ? null
                        : expense.Supplier.SupplierName,
                    SourceType = expense.SourceType,
                    PaidAmount = expense.Payments
                        .Select(payment => (decimal?)payment.Amount)
                        .Sum() ?? 0m,
                    IsVoided = expense.IsVoided,
                    VoidedAt = expense.VoidedAt,
                    VoidReason = expense.VoidReason,
                    HasPaymentAllocations = expense.Payments.Any()
                })
                .ToListAsync(cancellationToken);

            return View(new ExpenseIndexViewModel
            {
                SearchTitle = searchTitle,
                CategoryId = categoryId,
                DateFrom = dateFrom,
                DateTo = dateTo,
                SourceType = sourceType,
                PaymentStatus = paymentStatus,
                Categories = categories,
                Expenses = rows
            });
        }

        [HttpGet]
        public async Task<IActionResult> Details(
            int id,
            CancellationToken cancellationToken)
        {
            var expense = await _context.Expenses
                .AsNoTracking()
                .Include(item => item.ExpenseCategory)
                .Include(item => item.Supplier)
                .Include(item => item.CreatedByUser)
                .Include(item => item.GroceryPurchase)
                .Include(item => item.Payments)
                    .ThenInclude(payment => payment.RecordedByUser)
                .Include(item => item.Payments)
                    .ThenInclude(payment => payment.PurchasePayment)
                .FirstOrDefaultAsync(item => item.ExpenseId == id,
                    cancellationToken);

            if (expense is null)
            {
                return NotFound();
            }

            var paymentSummary = await _expenseManagementService
                .GetExpensePaymentSummaryAsync(id, cancellationToken);

            if (paymentSummary is null)
            {
                return NotFound();
            }

            return View(new ExpenseDetailsViewModel
            {
                Expense = expense,
                PaymentSummary = paymentSummary
            });
        }

        [HttpGet]
        public async Task<IActionResult> Create(CancellationToken cancellationToken)
        {
            var viewModel = await CreateFormViewModelAsync(
                new Expense
                {
                    ExpenseDate = DateTime.Today,
                    SourceType = "Manual"
                },
                cancellationToken);

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(
            int id,
            CancellationToken cancellationToken)
        {
            var expense = await _context.Expenses
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.ExpenseId == id,
                    cancellationToken);

            if (expense is null)
            {
                return NotFound();
            }

            if (expense.SourceType != "Manual" || expense.IsVoided)
            {
                return RedirectToAction(nameof(Details), new { id });
            }

            bool hasPaymentAllocations = await _context.ExpensePayments
                .AsNoTracking()
                .AnyAsync(payment => payment.ExpenseId == id, cancellationToken);

            if (hasPaymentAllocations)
            {
                return RedirectToAction(nameof(Details), new { id });
            }

            var viewModel = await CreateFormViewModelAsync(
                expense,
                cancellationToken);

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Void(
            int id,
            string? reason,
            CancellationToken cancellationToken)
        {
            var result = await _expenseManagementService.VoidExpenseAsync(
                id,
                reason,
                cancellationToken);

            if (result.Succeeded)
            {
                TempData["ExpenseSuccess"] = "Expense voided successfully.";
            }
            else
            {
                TempData["ExpenseError"] = string.Join(
                    " ",
                    result.Errors.Select(error => error.ErrorMessage)
                        .Where(message => !string.IsNullOrWhiteSpace(message)));
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        private async Task<ExpenseFormViewModel> CreateFormViewModelAsync(
            Expense expense,
            CancellationToken cancellationToken)
        {
            var categories = await _context.ExpenseCategories
                .AsNoTracking()
                .Where(category => category.IsActive)
                .OrderBy(category => category.Name)
                .Select(category => new SelectListItem
                {
                    Value = category.ExpenseCategoryId.ToString(),
                    Text = category.Name
                })
                .ToListAsync(cancellationToken);

            var suppliers = await _context.Suppliers
                .AsNoTracking()
                .Where(supplier => supplier.IsActive)
                .OrderBy(supplier => supplier.SupplierName)
                .Select(supplier => new SelectListItem
                {
                    Value = supplier.SupplierId.ToString(),
                    Text = supplier.SupplierName
                })
                .ToListAsync(cancellationToken);

            return new ExpenseFormViewModel
            {
                Expense = expense,
                Categories = categories,
                Suppliers = suppliers
            };
        }
    }
}
