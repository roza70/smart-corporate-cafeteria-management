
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
    public class EmployeeController : Controller
    {
        private readonly CafeteriaDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public EmployeeController(
            CafeteriaDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // LOAD DEPARTMENTS FOR DROPDOWN
        private async Task LoadDepartmentsAsync(int? selectedDepartmentId = null)
        {
            var departments = await _context.Departments
                .OrderBy(d => d.DepartmentName)
                .ToListAsync();

            ViewBag.Departments = new SelectList(
                departments,
                "DepartmentId",
                "DepartmentName",
                selectedDepartmentId
            );
        }

        // DISPLAY EMPLOYEE LIST
        public async Task<IActionResult> Index()
        {
            var employees = await _context.Employees
                .Include(e => e.Department)
                .ToListAsync();

            // Find Employee IDs that have login accounts
            var employeeAccountIds = await _userManager.Users
                .Where(u => u.EmployeeId.HasValue)
                .Select(u => u.EmployeeId.Value)
                .ToListAsync();

            // Send account IDs to Employee Index View
            ViewBag.EmployeeAccountIds = employeeAccountIds.ToHashSet();

            return View(employees);
        }

        // DISPLAY CREATE EMPLOYEE PAGE
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadDepartmentsAsync();
            return View();
        }

        // CREATE EMPLOYEE
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Employee employee)
        {
            if (ModelState.IsValid)
            {
                _context.Employees.Add(employee);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Employee added successfully!";

                return RedirectToAction(nameof(Index));
            }

            await LoadDepartmentsAsync(employee.DepartmentId);
            return View(employee);
        }

        // DISPLAY EDIT EMPLOYEE PAGE
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.EmployeeId == id);

            if (employee == null)
                return NotFound();

            await LoadDepartmentsAsync(employee.DepartmentId);
            return View(employee);
        }

        // UPDATE EMPLOYEE
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Employee employee)
        {
            if (id != employee.EmployeeId)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Employees.Update(employee);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] =
                        "Employee updated successfully!";

                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _context.Employees.AnyAsync(
                        e => e.EmployeeId == id))
                    {
                        return NotFound();
                    }

                    throw;
                }
            }

            await LoadDepartmentsAsync(employee.DepartmentId);
            return View(employee);
        }

        // DISPLAY EMPLOYEE DETAILS
        public async Task<IActionResult> Details(int id)
        {
            var employee = await _context.Employees
                .Include(e => e.Department)
                .FirstOrDefaultAsync(e => e.EmployeeId == id);

            if (employee == null)
                return NotFound();

            return View(employee);
        }

        // DELETE EMPLOYEE
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.EmployeeId == id);

            if (employee == null)
                return NotFound();

            _context.Employees.Remove(employee);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Employee deleted successfully!";

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // ADMIN: RESET EMPLOYEE PASSWORD
        // ==========================================

        // GET: Employee/ResetPassword?employeeId=1
        [HttpGet]
        public async Task<IActionResult> ResetPassword(int employeeId)
        {
            var employee = await _context.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.EmployeeId == employeeId);

            if (employee == null)
                return NotFound();

            var user = await _userManager.Users
                .FirstOrDefaultAsync(u => u.EmployeeId == employeeId);

            if (user == null)
            {
                TempData["ErrorMessage"] =
                    "No login account was found for this employee.";

                return RedirectToAction(nameof(Index));
            }

            var model = new StaffPasswordResetViewModel
            {
                UserId = user.Id
            };

            await LoadResetPasswordDetails(user);

            return View(model);
        }

        // POST: Employee/ResetPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(
            StaffPasswordResetViewModel model)
        {
            var user = await _userManager.FindByIdAsync(model.UserId);

            // Ensure this is an Employee account.
            // Never allow this action to reset a Staff account.
            if (user == null || user.EmployeeId == null)
                return NotFound();

            if (!ModelState.IsValid)
            {
                await LoadResetPasswordDetails(user);
                return View(model);
            }

            // Require password change after Admin reset.
            user.MustChangePassword = true;

            var token =
                await _userManager.GeneratePasswordResetTokenAsync(user);

            var result = await _userManager.ResetPasswordAsync(
                user,
                token,
                model.NewPassword);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                await LoadResetPasswordDetails(user);
                return View(model);
            }

            TempData["SuccessMessage"] =
                "Employee password reset successfully. " +
                "The employee must change the temporary password at next login.";

            return RedirectToAction(nameof(Index));
        }

        // LOAD EMPLOYEE RESET PAGE INFORMATION
        private async Task LoadResetPasswordDetails(
            ApplicationUser user)
        {
            ViewBag.EmployeeEmail = user.Email;
            ViewBag.EmployeeId = user.EmployeeId;
        }
    }
}
