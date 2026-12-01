
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.ViewModels;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin")]
    public class EmployeeAccountController : Controller
    {
        private readonly CafeteriaDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public EmployeeAccountController(
            CafeteriaDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: EmployeeAccount/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new EmployeeAccountViewModel();

            await LoadAvailableEmployees(model);

            return View(model);
        }

        // POST: EmployeeAccount/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            EmployeeAccountViewModel model)
        {
            await LoadAvailableEmployees(model);

            if (!ModelState.IsValid)
                return View(model);

            // Find selected employee
            var employee = await _context.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e =>
                    e.EmployeeId == model.EmployeeId);

            if (employee == null)
            {
                ModelState.AddModelError(
                    nameof(model.EmployeeId),
                    "Selected employee was not found.");

                return View(model);
            }

            if (string.IsNullOrWhiteSpace(employee.Email))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "This employee does not have an email address.");

                return View(model);
            }

            var email = employee.Email.Trim();

            // Check existing Employee account
            var existingEmployeeAccount = await _context.Users
                .AnyAsync(u => u.EmployeeId == model.EmployeeId);

            if (existingEmployeeAccount)
            {
                ModelState.AddModelError(
                    nameof(model.EmployeeId),
                    "This employee already has a login account.");

                return View(model);
            }

            // Check duplicate email
            var existingEmail = await _userManager
                .FindByEmailAsync(email);

            if (existingEmail != null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "An account with this email already exists.");

                return View(model);
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // Create Identity Account
                var user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    EmployeeId = model.EmployeeId,

                    // Force password change after first login
                    MustChangePassword = true
                };

                var result = await _userManager.CreateAsync(
                    user,
                    model.Password);

                if (!result.Succeeded)
                {
                    await transaction.RollbackAsync();

                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(
                            nameof(model.Password),
                            error.Description);
                    }

                    return View(model);
                }

                // Assign Employee Role
                var roleResult = await _userManager.AddToRoleAsync(
                    user,
                    "Employee");

                if (!roleResult.Succeeded)
                {
                    await transaction.RollbackAsync();

                    foreach (var error in roleResult.Errors)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            error.Description);
                    }

                    return View(model);
                }

                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    $"Login account created successfully for {employee.EmployeeName}. " +
                    "The employee must change the temporary password after first login.";

                return RedirectToAction(nameof(Create));
            }
            catch
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                    string.Empty,
                    "An unexpected error occurred while creating the account.");

                return View(model);
            }
        }

        // Load employees without login accounts
        private async Task LoadAvailableEmployees(
            EmployeeAccountViewModel model)
        {
            model.AvailableEmployees = await _context.Employees
                .AsNoTracking()
                .Where(e =>
                    !_context.Users.Any(u =>
                        u.EmployeeId == e.EmployeeId))
                .OrderBy(e => e.EmployeeName)
                .Select(e => new SelectListItem
                {
                    Value = e.EmployeeId.ToString(),
                    Text = e.EmployeeName +
                           " (ID: " + e.EmployeeId + ") - " +
                           e.Email
                })
                .ToListAsync();
        }
    }
}
