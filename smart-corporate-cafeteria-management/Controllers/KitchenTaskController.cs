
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

        // GET: KitchenTask/Index
        public async Task<IActionResult> Index()
        {
            ViewBag.CanUpdateTaskStatus = false;
            ViewBag.CanAssignKitchenTasks = false;

            // Admin can view all tasks and assign tasks.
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

            bool isManager = await IsStaffManagerAsync(staffId.Value);

            ViewBag.CanAssignKitchenTasks = isManager;

            bool canUpdateStatus =
                !isManager &&
                await IsTaskExecutionStaffAsync(staffId.Value);

            ViewBag.CanUpdateTaskStatus = canUpdateStatus;

            IQueryable<KitchenTask> query = _context.KitchenTasks
                .AsNoTracking()
                .Include(t => t.AssignedToStaff);

            // Non-manager kitchen staff can see only their own tasks.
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
            bool isAdmin = User.IsInRole("Admin");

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
            bool isAdmin = User.IsInRole("Admin");

            if (!isAdmin)
            {
                bool allowed = await IsCurrentUserManagerAsync();

                if (!allowed)
                    return Forbid();
            }

            // Validate that selected staff member is active.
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
            else if (!isAdmin)
            {
                // Kitchen Manager can assign only kitchen execution staff.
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

                bool validDesignation =
                    assignedRoles.Any(role =>
                        role == "Chef" ||
                        role == "Cook" ||
                        role == "Kitchen Assistant");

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

        // GET: KitchenTask/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            // Only Admin can edit tasks.
            if (!User.IsInRole("Admin"))
                return Forbid();

            var task = await _context.KitchenTasks
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.TaskID == id);

            if (task == null)
                return NotFound();

            await LoadAssignableStaffAsync(isAdmin: true);

            return View(task);
        }

        // POST: KitchenTask/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("TaskTitle,Description,TaskDate,AssignedToStaffID,Priority")]
            KitchenTask model)
        {
            // Only Admin can edit tasks.
            if (!User.IsInRole("Admin"))
                return Forbid();

            var task = await _context.KitchenTasks
                .FirstOrDefaultAsync(t => t.TaskID == id);

            if (task == null)
                return NotFound();

            // Admin can select any active cafeteria staff member.
            bool validActiveStaff = await _context.CafeteriaStaff
                .AnyAsync(s =>
                    s.StaffID == model.AssignedToStaffID &&
                    s.Status);

            if (!validActiveStaff)
            {
                ModelState.AddModelError(
                    "AssignedToStaffID",
                    "Please select an active staff member.");
            }

            if (!ModelState.IsValid)
            {
                await LoadAssignableStaffAsync(isAdmin: true);
                return View(model);
            }

            // Update only editable fields.
            // Existing task status and creator information are preserved.
            task.TaskTitle = model.TaskTitle;
            task.Description = model.Description;
            task.TaskDate = model.TaskDate;
            task.AssignedToStaffID = model.AssignedToStaffID;
            task.Priority = model.Priority;
            task.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Kitchen task updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // GET: KitchenTask/Delete/5
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            if (!User.IsInRole("Admin"))
                return Forbid();

            var task = await _context.KitchenTasks
                .AsNoTracking()
                .Include(t => t.AssignedToStaff)
                .FirstOrDefaultAsync(t => t.TaskID == id);

            if (task == null)
                return NotFound();

            return View(task);
        }

        // POST: KitchenTask/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!User.IsInRole("Admin"))
                return Forbid();

            var task = await _context.KitchenTasks
                .FirstOrDefaultAsync(t => t.TaskID == id);

            if (task == null)
                return NotFound();

            _context.KitchenTasks.Remove(task);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Kitchen task deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        // POST: KitchenTask/UpdateStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(
            int id,
            string status)
        {
            var task = await _context.KitchenTasks
                .FirstOrDefaultAsync(t => t.TaskID == id);

            if (task == null)
                return NotFound();

            // Admin cannot update task status.
            if (User.IsInRole("Admin"))
                return Forbid();

            if (!User.IsInRole("Kitchen Staff"))
                return Forbid();

            int? staffId = await GetCurrentActiveStaffIdAsync();

            if (staffId == null)
                return Forbid();

            bool isManager =
                await IsStaffManagerAsync(staffId.Value);

            if (isManager)
                return Forbid();

            bool isEligibleStaff =
                await IsTaskExecutionStaffAsync(staffId.Value);

            if (!isEligibleStaff)
                return Forbid();

            // Staff can update only their own assigned task.
            if (task.AssignedToStaffID != staffId.Value)
                return Forbid();

            if (status != "In Progress" &&
                status != "Completed")
            {
                return BadRequest("Invalid task status.");
            }

            // Enforce Pending -> In Progress -> Completed.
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

            task.Status = status;
            task.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                $"Task status updated to {status} successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Get current user's active staff ID.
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

        // Check Cafeteria Manager designation.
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

        // Check whether staff designation allows task status updates.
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

        // Check whether current user is a Cafeteria Manager.
        private async Task<bool> IsCurrentUserManagerAsync()
        {
            int? staffId = await GetCurrentActiveStaffIdAsync();

            if (staffId == null)
                return false;

            return await IsStaffManagerAsync(staffId.Value);
        }

        // Find a designation RoleID.
        private async Task<int?> GetRoleIdAsync(
            params string[] roleNames)
        {
            return await _context.StaffRoles
                .Where(r => roleNames.Contains(r.RoleName))
                .Select(r => (int?)r.RoleID)
                .FirstOrDefaultAsync();
        }

        // Load staff members into the Assign To dropdown.
        private async Task LoadAssignableStaffAsync(bool isAdmin)
        {
            var staffOptions = new List<SelectListItem>();

            if (isAdmin)
            {
                // STEP 1: Get every active cafeteria staff member.
                // No designation restriction for Admin.
                var activeStaff = await _context.CafeteriaStaff
                    .AsNoTracking()
                    .Where(s => s.Status)
                    .OrderBy(s => s.StaffName)
                    .ToListAsync();

                var staffIds = activeStaff
                    .Select(s => s.StaffID)
                    .ToList();

                // STEP 2: Get the designations of those staff members.
                var roleRows = await (
                    from assignment in _context.StaffRoleAssignments
                    join role in _context.StaffRoles
                        on assignment.RoleID equals role.RoleID
                    where staffIds.Contains(assignment.StaffID)
                    select new
                    {
                        assignment.StaffID,
                        role.RoleName
                    })
                    .ToListAsync();

                // STEP 3: Group designations by StaffID.
                // This prevents duplicate staff entries.
                var roleLookup = roleRows
                    .GroupBy(x => x.StaffID)
                    .ToDictionary(
                        g => g.Key,
                        g => string.Join(
                            ", ",
                            g.Select(x => x.RoleName).Distinct())
                    );

                // STEP 4: Create one dropdown item per staff member.
                staffOptions = activeStaff
                    .Select(s =>
                    {
                        string designation =
                            roleLookup.TryGetValue(
                                s.StaffID,
                                out var roles)
                            ? roles
                            : "Designation Not Assigned";

                        return new SelectListItem
                        {
                            Value = s.StaffID.ToString(),
                            Text = $"{s.StaffName} ({designation})"
                        };
                    })
                    .ToList();
            }
            else
            {
                // Kitchen Manager can assign only kitchen execution staff.
                string[] allowedRoles =
                {
                    "Chef",
                    "Cook",
                    "Kitchen Assistant"
                };

                var kitchenStaff = await (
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
                    .ToListAsync();

                // Group multiple roles under one staff member.
                staffOptions = kitchenStaff
                    .GroupBy(s => s.StaffID)
                    .Select(g => new SelectListItem
                    {
                        Value = g.Key.ToString(),
                        Text = $"{g.First().StaffName} " +
                               $"({string.Join(", ",
                                   g.Select(x => x.RoleName).Distinct())})"
                    })
                    .OrderBy(s => s.Text)
                    .ToList();
            }

            ViewBag.AssignableStaff = new SelectList(
                staffOptions,
                "Value",
                "Text"
            );
        }
    }
}
