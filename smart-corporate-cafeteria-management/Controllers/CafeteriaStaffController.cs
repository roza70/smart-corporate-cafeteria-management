
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.ViewModels;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CafeteriaStaffController : Controller
    {
        private readonly CafeteriaDbContext _context;

        public CafeteriaStaffController(CafeteriaDbContext context)
        {
            _context = context;
        }

        // Active Staff List
        public async Task<IActionResult> Index()
        {
            var staffMembers = await _context.CafeteriaStaff
                .AsNoTracking()
                .Where(s => s.Status)
                .OrderBy(s => s.StaffID)
                .ToListAsync();

            return View(staffMembers);
        }

        // Inactive Staff List
        public async Task<IActionResult> Inactive()
        {
            var staffMembers = await _context.CafeteriaStaff
                .AsNoTracking()
                .Where(s => !s.Status)
                .OrderBy(s => s.StaffID)
                .ToListAsync();

            return View(staffMembers);
        }

        // GET: Create Staff
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadStaffRoles();
            return View();
        }

        // POST: Create Staff
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CafeteriaStaffViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadStaffRoles(model.StaffRole);
                return View(model);
            }

            if (model.StaffRole == "Procurement Officer")
            {
                ModelState.AddModelError(
                    nameof(model.StaffRole),
                    "This designation cannot be selected here.");

                await LoadStaffRoles(model.StaffRole);
                return View(model);
            }

            var selectedRole = await _context.StaffRoles
                .FirstOrDefaultAsync(r => r.RoleName == model.StaffRole);

            if (selectedRole == null)
            {
                ModelState.AddModelError(
                    nameof(model.StaffRole),
                    "Please select a valid staff designation.");

                await LoadStaffRoles(model.StaffRole);
                return View(model);
            }

            var existingNID = await _context.CafeteriaStaff
                .AnyAsync(s => s.NIDNumber == model.NIDNumber);

            if (existingNID)
            {
                ModelState.AddModelError(
                    nameof(model.NIDNumber),
                    "This NID number already exists.");

                await LoadStaffRoles(model.StaffRole);
                return View(model);
            }

            var staff = new CafeteriaStaff
            {
                StaffName = model.StaffName,
                NIDNumber = model.NIDNumber,
                Gender = model.Gender,
                DateOfBirth = model.DateOfBirth,
                PhoneNumber = model.PhoneNumber,
                Address = model.Address,
                JoiningDate = model.JoiningDate,
                Salary = model.Salary,
                Status = model.Status
            };

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                _context.CafeteriaStaff.Add(staff);
                await _context.SaveChangesAsync();

                var assignment = new StaffRoleAssignment
                {
                    StaffID = staff.StaffID,
                    RoleID = selectedRole.RoleID
                };

                _context.StaffRoleAssignments.Add(assignment);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    "Staff member created successfully.";

                return RedirectToAction(
                    staff.Status ? nameof(Index) : nameof(Inactive));
            }
            catch
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                    string.Empty,
                    "Unable to save staff information. Please try again.");

                await LoadStaffRoles(model.StaffRole);
                return View(model);
            }
        }

        // POST: Deactivate Staff
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(int id)
        {
            var staff = await _context.CafeteriaStaff
                .FirstOrDefaultAsync(s => s.StaffID == id);

            if (staff == null)
                return NotFound();

            if (staff.Status)
            {
                staff.Status = false;
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Staff member deactivated successfully.";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Activate Staff
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activate(int id)
        {
            var staff = await _context.CafeteriaStaff
                .FirstOrDefaultAsync(s => s.StaffID == id);

            if (staff == null)
                return NotFound();

            if (!staff.Status)
            {
                staff.Status = true;
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Staff member activated successfully.";
            }

            return RedirectToAction(nameof(Inactive));
        }

        // GET: Delete Confirmation Page
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var staff = await _context.CafeteriaStaff
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.StaffID == id);

            if (staff == null)
                return NotFound();

            return View(staff);
        }

        // POST: Permanently Delete Staff
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var staff = await _context.CafeteriaStaff
                .FirstOrDefaultAsync(s => s.StaffID == id);

            if (staff == null)
                return NotFound();

            bool wasActive = staff.Status;

            // Check linked login account
            bool hasLoginAccount = await _context.Users
                .AnyAsync(u => u.StaffID == id);

            if (hasLoginAccount)
            {
                TempData["ErrorMessage"] =
                    "This staff member has a linked login account. " +
                    "Resolve the account before permanent deletion.";

                return RedirectToAction(
                    wasActive ? nameof(Index) : nameof(Inactive));
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // Remove role assignments
                var assignments = await _context.StaffRoleAssignments
                    .Where(a => a.StaffID == id)
                    .ToListAsync();

                _context.StaffRoleAssignments.RemoveRange(assignments);

                // Remove staff
                _context.CafeteriaStaff.Remove(staff);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    "Staff member permanently deleted successfully.";

                return RedirectToAction(
                    wasActive ? nameof(Index) : nameof(Inactive));
            }
            catch
            {
                await transaction.RollbackAsync();

                TempData["ErrorMessage"] =
                    "Staff could not be deleted because related records exist. " +
                    "The staff record has been kept safely.";

                return RedirectToAction(
                    wasActive ? nameof(Index) : nameof(Inactive));
            }
        }

        // GET: Edit Staff
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var staff = await _context.CafeteriaStaff
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.StaffID == id);

            if (staff == null)
                return NotFound();

            var assignment = await _context.StaffRoleAssignments
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.StaffID == id);

            var roleName = string.Empty;

            if (assignment != null)
            {
                roleName = await _context.StaffRoles
                    .Where(r => r.RoleID == assignment.RoleID)
                    .Select(r => r.RoleName)
                    .FirstOrDefaultAsync() ?? string.Empty;
            }

            var model = new CafeteriaStaffViewModel
            {
                StaffName = staff.StaffName,
                NIDNumber = staff.NIDNumber,
                Gender = staff.Gender,
                DateOfBirth = staff.DateOfBirth,
                PhoneNumber = staff.PhoneNumber ?? string.Empty,
                Address = staff.Address,
                JoiningDate = staff.JoiningDate,
                Salary = staff.Salary,
                Status = staff.Status,
                StaffRole = roleName
            };

            await LoadStaffRoles(roleName);

            return View(model);
        }

        // POST: Edit Staff
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            CafeteriaStaffViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadStaffRoles(model.StaffRole);
                return View(model);
            }

            var staff = await _context.CafeteriaStaff
                .FirstOrDefaultAsync(s => s.StaffID == id);

            if (staff == null)
                return NotFound();

            if (model.StaffRole == "Procurement Officer")
            {
                ModelState.AddModelError(
                    nameof(model.StaffRole),
                    "This designation cannot be selected here.");

                await LoadStaffRoles(model.StaffRole);
                return View(model);
            }

            var selectedRole = await _context.StaffRoles
                .FirstOrDefaultAsync(r => r.RoleName == model.StaffRole);

            if (selectedRole == null)
            {
                ModelState.AddModelError(
                    nameof(model.StaffRole),
                    "Please select a valid staff designation.");

                await LoadStaffRoles(model.StaffRole);
                return View(model);
            }

            var existingNID = await _context.CafeteriaStaff
                .AnyAsync(s =>
                    s.NIDNumber == model.NIDNumber &&
                    s.StaffID != id);

            if (existingNID)
            {
                ModelState.AddModelError(
                    nameof(model.NIDNumber),
                    "This NID number already exists.");

                await LoadStaffRoles(model.StaffRole);
                return View(model);
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                staff.StaffName = model.StaffName;
                staff.NIDNumber = model.NIDNumber;
                staff.Gender = model.Gender;
                staff.DateOfBirth = model.DateOfBirth;
                staff.PhoneNumber = model.PhoneNumber;
                staff.Address = model.Address;
                staff.JoiningDate = model.JoiningDate;
                staff.Salary = model.Salary;
                staff.Status = model.Status;

                var assignment = await _context.StaffRoleAssignments
                    .FirstOrDefaultAsync(a => a.StaffID == id);

                if (assignment == null)
                {
                    assignment = new StaffRoleAssignment
                    {
                        StaffID = id,
                        RoleID = selectedRole.RoleID
                    };

                    _context.StaffRoleAssignments.Add(assignment);
                }
                else
                {
                    assignment.RoleID = selectedRole.RoleID;
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    "Staff information updated successfully.";

                return RedirectToAction(
                    staff.Status ? nameof(Index) : nameof(Inactive));
            }
            catch
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                    string.Empty,
                    "Unable to update staff information. Please try again.");

                await LoadStaffRoles(model.StaffRole);
                return View(model);
            }
        }

        // Load Staff Designations
        private async Task LoadStaffRoles(string? selectedRole = null)
        {
            var roles = await _context.StaffRoles
                .AsNoTracking()
                .Where(r => r.RoleName != "Procurement Officer")
                .OrderBy(r => r.RoleName)
                .ToListAsync();

            ViewBag.AvailableRoles = new SelectList(
                roles,
                "RoleName",
                "RoleName",
                selectedRole
            );
        }
    }
}
