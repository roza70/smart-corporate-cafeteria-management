
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin")]
    public class EmployeeController : Controller
    {
        private readonly CafeteriaDbContext _context;

        public EmployeeController(CafeteriaDbContext context)
        {
            _context = context;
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
            {
                return NotFound();
            }

            await LoadDepartmentsAsync(employee.DepartmentId);

            return View(employee);
        }

        // UPDATE EMPLOYEE
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Employee employee)
        {
            if (id != employee.EmployeeId)
            {
                return NotFound();
            }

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
            {
                return NotFound();
            }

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
            {
                return NotFound();
            }

            _context.Employees.Remove(employee);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Employee deleted successfully!";

            return RedirectToAction(nameof(Index));
        }
    }
}
