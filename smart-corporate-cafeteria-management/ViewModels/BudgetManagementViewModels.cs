using Microsoft.AspNetCore.Mvc.Rendering;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.Services;

namespace smart_corporate_cafeteria_management.ViewModels
{
    public sealed class BudgetIndexViewModel
    {
        public string? Search { get; set; }
        public int? CategoryId { get; set; }
        public string? PeriodType { get; set; }
        public int? Year { get; set; }
        public List<SelectListItem> Categories { get; set; } = new();
        public List<Budget> Budgets { get; set; } = new();
    }

    public sealed class BudgetFormViewModel
    {
        public Budget Budget { get; set; } = new();
        public List<SelectListItem> Categories { get; set; } = new();
    }

    public sealed class BudgetDetailsViewModel
    {
        public Budget Budget { get; set; } = new();
        public List<Expense> Expenses { get; set; } = new();
        public BudgetFinancialSummary FinancialSummary { get; set; } = new(0m, 0m, 0m, 0m, 0m, 0m);
    }
}
