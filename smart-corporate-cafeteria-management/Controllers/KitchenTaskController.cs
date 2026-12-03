
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Kitchen Staff")]
    public class KitchenTaskController : Controller
    {
        private readonly CafeteriaDbContext _context;

        public KitchenTaskController(CafeteriaDbContext context)
        {
            _context = context;
        }

        // Display tasks according to login role and staff designation
        public async Task<IActionResult> Index()
        {
            ViewBag.CanUpdateTaskStatus = false;
            ViewBag.CanAssignKitchenTasks = false;

            // Admin can view all tasks and assign tasks
            // Admin cannot update task status
            if (User.IsInRole("Admin"))
            {
                ViewBag.CanAssignKitchenTasks = true;

                var allTasks = await _context.KitchenTasks
                    .AsNoTracking()
                    .Include(t => t.AssignedToStaff)
                    .OrderByDescending(t => t.TaskDate)
                    .ToListAsync();

                return View(allTasks);
            }

            int? staffId = await GetCurrentActiveStaffIdAsync();

            if (staffId == null)
                return Forbid();

            // Check Cafeteria Manager designation
            bool isManager = await IsStaffManagerAsync(staffId.Value);

            // Cafeteria Manager can assign tasks
            ViewBag.CanAssignKitchenTasks = isManager;

            // Only Chef, Cook and Kitchen Assistant can update status
            bool canUpdateStatus =
                !isManager &&
                await IsTaskExecutionStaffAsync(staffId.Value);

            ViewBag.CanUpdateTaskStatus = canUpdateStatus;

            IQueryable<KitchenTask> query = _context.KitchenTasks
                .AsNoTracking()
                .Include(t => t.AssignedToStaff);

            // Manager can view all tasks
            // Other kitchen staff can view their own tasks only
            if (!isManager)
            {
                query = query.Where(t =>
                    t.AssignedToStaffID == staffId.Value);
            }

            var tasks = await query
                .OrderByDescending(t => t.TaskDate)
                .ToListAsync();

            return View(tasks);
        }

        // GET: KitchenTask/Create
        public async Task<IActionResult> Create()
        {
            var isAdmin = User.IsInRole("Admin");

            if (!isAdmin)
            {
                bool allowed = await IsCurrentUserManagerAsync();

                if (!allowed)
                    return Forbid();
            }

            await LoadAssignableStaffAsync(isAdmin);

            return View();
        }

        // POST: KitchenTask/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(KitchenTask task)
        {
            var isAdmin = User.IsInRole("Admin");

            if (!isAdmin)
            {
                bool allowed = await IsCurrentUserManagerAsync();

                if (!allowed)
                    return Forbid();
            }

            // Validate the assigned staff member
            var assignedStaff = await _context.CafeteriaStaff
                .AsNoTracking()
                .FirstOrDefaultAsync(s =>
                    s.StaffID == task.AssignedToStaffID &&
                    s.Status);

            if (assignedStaff == null)
            {
                ModelState.AddModelError(
                    "AssignedToStaffID",
                    "Please select an active staff member.");
            }
            else
            {
                var assignedRoles =
                    await _context.StaffRoleAssignments
                        .Join(
                            _context.StaffRoles,
                            assignment => assignment.RoleID,
                            role => role.RoleID,
                            (assignment, role) => new
                            {
                                assignment.StaffID,
                                role.RoleName
                            })
                        .Where(x =>
                            x.StaffID == task.AssignedToStaffID)
                        .Select(x => x.RoleName)
                        .ToListAsync();

                bool validDesignation;

                if (isAdmin)
                {
                    // Admin can assign tasks to Cafeteria Managers
                    validDesignation =
                        assignedRoles.Contains("Cafeteria Manager");
                }
                else
                {
                    // Cafeteria Manager can assign tasks to
                    // Chef, Cook and Kitchen Assistant
                    validDesignation =
                        assignedRoles.Any(role =>
                            role == "Chef" ||
                            role == "Cook" ||
                            role == "Kitchen Assistant");
                }

                if (!validDesignation)
                {
                    ModelState.AddModelError(
                        "AssignedToStaffID",
                        "You cannot assign a task to this designation.");
                }
            }

            if (!ModelState.IsValid)
            {
                await LoadAssignableStaffAsync(isAdmin);
                return View(task);
            }

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Forbid();

            task.CreatedByUserId = userId;
            task.Status = "Pending";
            task.CreatedAt = DateTime.Now;
            task.UpdatedAt = null;

            _context.KitchenTasks.Add(task);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Kitchen task assigned successfully.";

            return RedirectToAction(nameof(Index));
        }

        // POST: KitchenTask/UpdateStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(
            int id,
            string status)
        {
            // Find the task
            var task = await _context.KitchenTasks
                .FirstOrDefaultAsync(t => t.TaskID == id);

            if (task == null)
                return NotFound();

            // Admin is not allowed to update task status
            if (User.IsInRole("Admin"))
                return Forbid();

            // Only Kitchen Staff can update task status
            if (!User.IsInRole("Kitchen Staff"))
                return Forbid();

            // Get current active staff profile
            int? staffId = await GetCurrentActiveStaffIdAsync();

            if (staffId == null)
                return Forbid();

            // Cafeteria Manager cannot update task status
            bool isManager =
                await IsStaffManagerAsync(staffId.Value);

            if (isManager)
                return Forbid();

            // Only Chef, Cook and Kitchen Assistant can update status
            bool isEligibleStaff =
                await IsTaskExecutionStaffAsync(staffId.Value);

            if (!isEligibleStaff)
                return Forbid();

            // Staff can update only their own assigned task
            if (task.AssignedToStaffID != staffId.Value)
                return Forbid();

            // Only these status values are accepted
            if (status != "In Progress" &&
                status != "Completed")
            {
                return BadRequest("Invalid task status.");
            }

            // Enforce the preparation workflow
            bool validTransition =
                (task.Status == "Pending" &&
                 status == "In Progress")
                ||
                (task.Status == "In Progress" &&
                 status == "Completed");

            if (!validTransition)
            {
                TempData["ErrorMessage"] =
                    "Invalid status transition. Follow Pending → In Progress → Completed.";

                return RedirectToAction(nameof(Index));
            }

            // Update task status
            task.Status = status;
            task.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                $"Task status updated to {status} successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Get current user's active staff ID
        private async Task<int?> GetCurrentActiveStaffIdAsync()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return null;

            var currentUser = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (currentUser?.StaffID == null)
                return null;

            int staffId = currentUser.StaffID.Value;

            bool isActive = await _context.CafeteriaStaff
                .AnyAsync(s =>
                    s.StaffID == staffId &&
                    s.Status);

            if (!isActive)
                return null;

            return staffId;
        }

        // Check Cafeteria Manager designation
        private async Task<bool> IsStaffManagerAsync(int staffId)
        {
            return await _context.StaffRoleAssignments
                .Join(
                    _context.StaffRoles,
                    assignment => assignment.RoleID,
                    role => role.RoleID,
                    (assignment, role) => new
                    {
                        assignment.StaffID,
                        role.RoleName
                    })
                .AnyAsync(x =>
                    x.StaffID == staffId &&
                    x.RoleName == "Cafeteria Manager");
        }

        // Check whether staff designation allows task status updates
        private async Task<bool> IsTaskExecutionStaffAsync(int staffId)
        {
            string[] allowedDesignations =
            {
                "Chef",
                "Cook",
                "Kitchen Assistant"
            };

            return await _context.StaffRoleAssignments
                .Join(
                    _context.StaffRoles,
                    assignment => assignment.RoleID,
                    role => role.RoleID,
                    (assignment, role) => new
                    {
                        assignment.StaffID,
                        role.RoleName
                    })
                .AnyAsync(x =>
                    x.StaffID == staffId &&
                    allowedDesignations.Contains(x.RoleName));
        }

        // Check whether current user is a Cafeteria Manager
        private async Task<bool> IsCurrentUserManagerAsync()
        {
            int? staffId = await GetCurrentActiveStaffIdAsync();

            if (staffId == null)
                return false;

            return await IsStaffManagerAsync(staffId.Value);
        }

        // Find a designation RoleID
        private async Task<int?> GetRoleIdAsync(
            params string[] roleNames)
        {
            return await _context.StaffRoles
                .Where(r => roleNames.Contains(r.RoleName))
                .Select(r => (int?)r.RoleID)
                .FirstOrDefaultAsync();
        }

        // Load eligible staff members into dropdown
        private async Task LoadAssignableStaffAsync(bool isAdmin)
        {
            var allowedRoles = isAdmin
                ? new[] { "Cafeteria Manager" }
                : new[] { "Chef", "Cook", "Kitchen Assistant" };

            var staffList = await (
                from staff in _context.CafeteriaStaff
                join assignment in _context.StaffRoleAssignments
                    on staff.StaffID equals assignment.StaffID
                join role in _context.StaffRoles
                    on assignment.RoleID equals role.RoleID
                where staff.Status &&
                      allowedRoles.Contains(role.RoleName)
                select new
                {
                    staff.StaffID,
                    staff.StaffName,
                    role.RoleName
                })
                .Distinct()
                .OrderBy(s => s.StaffName)
                .ToListAsync();

            ViewBag.AssignableStaff = new SelectList(
                staffList.Select(s => new
                {
                    s.StaffID,
                    DisplayName = s.StaffName + " (" + s.RoleName + ")"
                }),
                "StaffID",
                "DisplayName"
            );
        }
    }
}
