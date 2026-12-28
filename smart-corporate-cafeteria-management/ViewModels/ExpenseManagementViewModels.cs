using Microsoft.AspNetCore.Mvc.Rendering;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.Services;

namespace smart_corporate_cafeteria_management.ViewModels
{
    public sealed class ExpenseIndexViewModel
    {
        public string? SearchTitle { get; set; }
        public int? CategoryId { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public string? SourceType { get; set; }
        public string? PaymentStatus { get; set; }
        public List<SelectListItem> Categories { get; set; } = new();
        public List<ExpenseListItemViewModel> Expenses { get; set; } = new();
    }

    public sealed class ExpenseListItemViewModel
    {
        public int ExpenseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime ExpenseDate { get; set; }
        public string? SupplierName { get; set; }
        public string SourceType { get; set; } = string.Empty;
        public decimal PaidAmount { get; set; }
        public bool IsVoided { get; set; }
        public DateTime? VoidedAt { get; set; }
        public string? VoidReason { get; set; }
        public bool HasPaymentAllocations { get; set; }

        public string PaymentStatus => PaidAmount <= 0
            ? "Unpaid"
            : PaidAmount >= Amount
                ? "Paid"
                : "Partially Paid";
    }

    public sealed class ExpenseFormViewModel
    {
        public Expense Expense { get; set; } = new();
        public List<SelectListItem> Categories { get; set; } = new();
        public List<SelectListItem> Suppliers { get; set; } = new();
    }

    public sealed class ExpenseDetailsViewModel
    {
        public Expense Expense { get; set; } = new();
        public ExpensePaymentSummary PaymentSummary { get; set; } = new(0m, 0m, 0m, "Unpaid");
    }
}
