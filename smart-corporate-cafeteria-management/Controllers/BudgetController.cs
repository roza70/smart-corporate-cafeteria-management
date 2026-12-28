using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.Services;
using smart_corporate_cafeteria_management.ViewModels;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Procurement Staff")]
    public class BudgetController : Controller
    {
        private readonly CafeteriaDbContext _context;
        private readonly IExpenseManagementService _expenseManagementService;

        public BudgetController(
            CafeteriaDbContext context,
            IExpenseManagementService expenseManagementService)
        {
            _context = context;
            _expenseManagementService = expenseManagementService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            int? categoryId,
            string? periodType,
            int? year,
            CancellationToken cancellationToken)
        {
            var budgets = _context.Budgets.AsNoTracking().AsQueryable();

            if (categoryId.HasValue)
            {
                budgets = budgets.Where(budget => budget.ExpenseCategoryId == categoryId.Value);
            }

            if (periodType is "Monthly" or "Yearly")
            {
                budgets = budgets.Where(budget => budget.PeriodType == periodType);
            }

            if (year.HasValue && year.Value is >= 1 and <= 9999)
            {
                budgets = budgets.Where(budget => budget.StartDate.Year == year.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim();
                if (int.TryParse(term.TrimStart('#'), out int budgetId))
                {
                    budgets = budgets.Where(budget =>
                        budget.BudgetId == budgetId || budget.ExpenseCategory!.Name.Contains(term));
                }
                else
                {
                    budgets = budgets.Where(budget => budget.ExpenseCategory!.Name.Contains(term));
                }
            }

            var categories = await CategoryOptionsAsync(cancellationToken);
            var rows = await budgets
                .Include(budget => budget.ExpenseCategory)
                .OrderByDescending(budget => budget.StartDate)
                .ThenByDescending(budget => budget.BudgetId)
                .ToListAsync(cancellationToken);

            return View(new BudgetIndexViewModel
            {
                Search = search,
                CategoryId = categoryId,
                PeriodType = periodType,
                Year = year,
                Categories = categories,
                Budgets = rows
            });
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
        {
            var budget = await _context.Budgets
                .AsNoTracking()
                .Include(item => item.ExpenseCategory)
                .Include(item => item.CreatedByUser)
                .FirstOrDefaultAsync(item => item.BudgetId == id, cancellationToken);

            if (budget is null)
            {
                return NotFound();
            }

            var financialSummary = await _expenseManagementService
                .GetBudgetFinancialSummaryAsync(id, cancellationToken);

            if (financialSummary is null)
            {
                return NotFound();
            }

            var expenses = await _context.Expenses
                .AsNoTracking()
                .Where(expense =>
                    expense.ExpenseCategoryId == budget.ExpenseCategoryId &&
                    expense.ExpenseDate >= budget.StartDate &&
                    expense.ExpenseDate <= budget.EndDate)
                .Include(expense => expense.ExpenseCategory)
                .Include(expense => expense.Supplier)
                .OrderByDescending(expense => expense.ExpenseDate)
                .ThenByDescending(expense => expense.ExpenseId)
                .ToListAsync(cancellationToken);

            return View(new BudgetDetailsViewModel
            {
                Budget = budget,
                Expenses = expenses,
                FinancialSummary = financialSummary
            });
        }

        [HttpGet]
        public async Task<IActionResult> Create(CancellationToken cancellationToken)
        {
            DateTime today = DateTime.Today;
            DateTime monthStart = new(today.Year, today.Month, 1);
            var budget = new Budget
            {
                PeriodType = "Monthly",
                StartDate = monthStart,
                EndDate = monthStart.AddMonths(1).AddDays(-1),
                IsActive = true
            };

            return View(await FormViewModelAsync(budget, cancellationToken));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            var budget = await _context.Budgets
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.BudgetId == id, cancellationToken);

            if (budget is null)
            {
                return NotFound();
            }

            return View(await FormViewModelAsync(budget, cancellationToken));
        }

        private async Task<BudgetFormViewModel> FormViewModelAsync(
            Budget budget,
            CancellationToken cancellationToken) => new()
        {
            Budget = budget,
            Categories = await CategoryOptionsAsync(cancellationToken)
        };

        private async Task<List<SelectListItem>> CategoryOptionsAsync(
            CancellationToken cancellationToken) => await _context.ExpenseCategories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .Select(category => new SelectListItem
            {
                Value = category.ExpenseCategoryId.ToString(),
                Text = category.Name
            })
            .ToListAsync(cancellationToken);
    }
}
