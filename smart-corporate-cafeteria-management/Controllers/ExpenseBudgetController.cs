using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.Services;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Procurement Staff")]
    [Route("api/expense-budget")]
    public class ExpenseBudgetController : ControllerBase
    {
        private readonly IExpenseManagementService _expenseManagementService;

        public ExpenseBudgetController(
            IExpenseManagementService expenseManagementService)
        {
            _expenseManagementService = expenseManagementService;
        }

        [HttpPost("budgets")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateBudget(
            [FromBody] Budget budget,
            CancellationToken cancellationToken)
        {
            budget.BudgetId = 0;
            budget.CreatedByUserId = CurrentUserId();
            var result = await _expenseManagementService.SaveBudgetAsync(
                budget, cancellationToken);

            return result.Succeeded
                ? Ok(new { result.EntityId })
                : ValidationProblem(ToModelState(result.Errors));
        }

        [HttpPut("budgets/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateBudget(
            int id,
            [FromBody] Budget budget,
            CancellationToken cancellationToken)
        {
            budget.BudgetId = id;
            budget.CreatedByUserId = CurrentUserId();
            var result = await _expenseManagementService.SaveBudgetAsync(
                budget, cancellationToken);

            return result.Succeeded
                ? Ok(new { result.EntityId })
                : ValidationProblem(ToModelState(result.Errors));
        }

        [HttpPost("expenses")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateExpense(
            [FromBody] Expense expense,
            CancellationToken cancellationToken)
        {
            expense.ExpenseId = 0;
            expense.CreatedByUserId = CurrentUserId();
            var result = await _expenseManagementService.SaveExpenseAsync(
                expense, cancellationToken);

            return result.Succeeded
                ? Ok(new { result.EntityId })
                : ValidationProblem(ToModelState(result.Errors));
        }

        [HttpPut("expenses/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateExpense(
            int id,
            [FromBody] Expense expense,
            CancellationToken cancellationToken)
        {
            expense.ExpenseId = id;
            expense.CreatedByUserId = CurrentUserId();
            var result = await _expenseManagementService.SaveExpenseAsync(
                expense, cancellationToken);

            return result.Succeeded
                ? Ok(new { result.EntityId })
                : ValidationProblem(ToModelState(result.Errors));
        }

        [HttpPost("expenses/{expenseId:int}/payments")]
        public async Task<IActionResult> RecordExpensePayment(
            int expenseId,
            [FromBody] ExpensePayment payment,
            CancellationToken cancellationToken)
        {
            payment.ExpenseId = expenseId;
            payment.ExpensePaymentId = 0;
            payment.RecordedByUserId = CurrentUserId();
            var result = await _expenseManagementService.RecordExpensePaymentAsync(
                payment, cancellationToken);

            return result.Succeeded
                ? Ok(new { result.EntityId })
                : ValidationProblem(ToModelState(result.Errors));
        }

        private string CurrentUserId() =>
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        private static ModelStateDictionary ToModelState(
            IReadOnlyList<System.ComponentModel.DataAnnotations.ValidationResult> errors)
        {
            var modelState = new ModelStateDictionary();
            foreach (var error in errors)
            {
                var keys = error.MemberNames?.ToArray() ?? Array.Empty<string>();
                if (keys.Length == 0)
                {
                    modelState.AddModelError(string.Empty, error.ErrorMessage ?? "The submitted values are invalid.");
                    continue;
                }

                foreach (var key in keys)
                {
                    modelState.AddModelError(key, error.ErrorMessage ?? "The submitted value is invalid.");
                }
            }

            return modelState;
        }
    }
}
