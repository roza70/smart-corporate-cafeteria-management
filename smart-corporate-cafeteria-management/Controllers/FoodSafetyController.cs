using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.ViewModels;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Kitchen Staff")]
    public partial class FoodSafetyController : Controller
    {
        private readonly CafeteriaDbContext _context;

        public FoodSafetyController(CafeteriaDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        // ---------- Daily execution ----------

        [HttpGet]
        public async Task<IActionResult> DailyChecklist()
        {
            return View(await GetDueTodayAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DailyChecklist(ExecutionInputModel input)
        {
            var row = (await GetDueTodayAsync())
                .FirstOrDefault(r => r.Checklist.ChecklistId == input.ChecklistId);

            if (row == null) return NotFound();
            if (!row.CanRecord) return Forbid();

            if (input.Status == "Failed" && string.IsNullOrWhiteSpace(input.Remarks))
                ModelState.AddModelError(nameof(input.Remarks), "Remarks are required when an activity failed.");

            if (!ModelState.IsValid)
            {
                ViewBag.Posted = input;
                return View(await GetDueTodayAsync());
            }

            var today = DateTime.Today;
            var execution = await _context.HygieneExecutions.FirstOrDefaultAsync(
                e => e.ChecklistId == input.ChecklistId && e.ExecutionDate == today);

            // A weekly task done earlier this week is corrected, not duplicated.
            if (execution == null && row.Current != null)
                execution = await _context.HygieneExecutions.FindAsync(row.Current.ExecutionId);

            if (execution == null)
            {
                execution = new HygieneExecution { ChecklistId = input.ChecklistId, ExecutionDate = today };
                _context.HygieneExecutions.Add(execution);
            }

            execution.Status = input.Status;
            execution.Remarks = input.Remarks?.Trim();
            execution.RecordedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            execution.RecordedAt = DateTime.Now;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Checklist result saved.";
            return RedirectToAction(nameof(DailyChecklist));
        }

        // ---------- Checklist management ----------

        public async Task<IActionResult> Checklists(string? search, string? status)
        {
            bool canManage = await CanManageAsync();
            int? staffId = await GetStaffIdAsync();
            if (!canManage && staffId == null) return Forbid();

            var query = _context.HygieneChecklists.AsNoTracking()
                .Include(c => c.AssignedStaff)
                .AsQueryable();

            if (!canManage) query = query.Where(c => c.AssignedStaffId == staffId);

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(c => c.Area.Contains(search) || c.Activity.Contains(search));

            var checklists = await query.OrderBy(c => c.Area).ThenBy(c => c.Activity).ToListAsync();
            var rows = await BuildRowsAsync(checklists, staffId);

            if (!string.IsNullOrEmpty(status))
                rows = rows.Where(r => r.Checklist.IsActive && r.Status == status).ToList();

            ViewBag.CanManage = canManage;
            ViewBag.Search = search;
            ViewBag.Status = status;
            return View(rows);
        }

        public async Task<IActionResult> ChecklistDetails(int id)
        {
            var checklist = await _context.HygieneChecklists.AsNoTracking()
                .Include(c => c.AssignedStaff)
                .Include(c => c.Executions.OrderByDescending(e => e.ExecutionDate).Take(30))
                    .ThenInclude(e => e.RecordedByUser)
                .FirstOrDefaultAsync(c => c.ChecklistId == id);

            if (checklist == null) return NotFound();

            bool canManage = await CanManageAsync();
            if (!canManage && checklist.AssignedStaffId != await GetStaffIdAsync()) return Forbid();

            ViewBag.CanManage = canManage;
            return View(checklist);
        }

        [HttpGet]
        public async Task<IActionResult> ChecklistCreate()
        {
            if (!await CanManageAsync()) return Forbid();
            await LoadStaffAsync();
            return View(new ChecklistFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChecklistCreate(ChecklistFormViewModel form)
        {
            if (!await CanManageAsync()) return Forbid();
            return await SaveAsync(new HygieneChecklist(), form);
        }

        [HttpGet]
        public async Task<IActionResult> ChecklistEdit(int id)
        {
            if (!await CanManageAsync()) return Forbid();

            var c = await _context.HygieneChecklists.FindAsync(id);
            if (c == null) return NotFound();

            await LoadStaffAsync();
            return View(new ChecklistFormViewModel
            {
                ChecklistId = c.ChecklistId,
                Area = c.Area,
                Activity = c.Activity,
                AssignedStaffId = c.AssignedStaffId,
                Frequency = c.Frequency,
                Notes = c.Notes,
                IsActive = c.IsActive
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChecklistEdit(ChecklistFormViewModel form)
        {
            if (!await CanManageAsync()) return Forbid();

            var checklist = await _context.HygieneChecklists.FindAsync(form.ChecklistId);
            if (checklist == null) return NotFound();

            return await SaveAsync(checklist, form);
        }

        // ---------- Helpers ----------

        private async Task<IActionResult> SaveAsync(HygieneChecklist checklist, ChecklistFormViewModel form)
        {
            if (!ChecklistFormViewModel.Areas.Contains(form.Area))
                ModelState.AddModelError(nameof(form.Area), "Choose a cleaning area from the list.");

            if (!ChecklistFormViewModel.Frequencies.Contains(form.Frequency))
                ModelState.AddModelError(nameof(form.Frequency), "Choose a valid frequency.");

            var staff = await LoadStaffAsync();
            if (form.AssignedStaffId != null && !staff.Any(s => s.StaffID == form.AssignedStaffId))
                ModelState.AddModelError(nameof(form.AssignedStaffId), "Select an active chef, cook or kitchen assistant.");

            if (!ModelState.IsValid) return View(form);

            checklist.Area = form.Area;
            checklist.Activity = form.Activity.Trim();
            checklist.AssignedStaffId = form.AssignedStaffId!.Value;
            checklist.Frequency = form.Frequency;
            checklist.Notes = form.Notes?.Trim();
            checklist.IsActive = form.IsActive;

            if (checklist.ChecklistId == 0) _context.HygieneChecklists.Add(checklist);

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Checklist saved.";
            return RedirectToAction(nameof(Checklists));
        }

        private async Task<List<CafeteriaStaff>> LoadStaffAsync()
        {
            string[] roles = { "Chef", "Cook", "Kitchen Assistant" };

            var staff = await _context.CafeteriaStaff.AsNoTracking()
                .Where(s => s.Status && s.StaffRoleAssignments.Any(a =>
                    _context.StaffRoles.Any(r => r.RoleID == a.RoleID && roles.Contains(r.RoleName))))
                .OrderBy(s => s.StaffName)
                .ToListAsync();

            ViewBag.Staff = new SelectList(staff, nameof(CafeteriaStaff.StaffID), nameof(CafeteriaStaff.StaffName));
            return staff;
        }

        private async Task<List<ChecklistRow>> GetDueTodayAsync()
        {
            bool canManage = await CanManageAsync();
            int? staffId = await GetStaffIdAsync();

            var query = _context.HygieneChecklists.AsNoTracking()
                .Include(c => c.AssignedStaff)
                .Where(c => c.IsActive);

            if (!canManage) query = query.Where(c => c.AssignedStaffId == staffId);

            var checklists = await query.OrderBy(c => c.Area).ThenBy(c => c.Activity).ToListAsync();
            return await BuildRowsAsync(checklists, staffId);
        }

        // Daily tasks look at today. Weekly tasks look at the week starting on Sunday.
        private async Task<List<ChecklistRow>> BuildRowsAsync(List<HygieneChecklist> checklists, int? staffId)
        {
            var today = DateTime.Today;
            var weekStart = today.AddDays(-(int)today.DayOfWeek);
            var ids = checklists.Select(c => c.ChecklistId).ToList();

            var recent = await _context.HygieneExecutions.AsNoTracking()
                .Where(e => ids.Contains(e.ChecklistId) && e.ExecutionDate >= weekStart)
                .OrderByDescending(e => e.ExecutionDate)
                .ToListAsync();

            return checklists.Select(c => new ChecklistRow(
                c,
                recent.FirstOrDefault(e => e.ChecklistId == c.ChecklistId &&
                    (c.Frequency == "Weekly" || e.ExecutionDate == today)),
                c.AssignedStaffId == staffId)).ToList();
        }

        // The staff ID of the logged-in user, only if that staff member is active.
        private async Task<int?> GetStaffIdAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            return await _context.Users.AsNoTracking()
                .Where(u => u.Id == userId && u.StaffID != null &&
                    _context.CafeteriaStaff.Any(s => s.StaffID == u.StaffID && s.Status))
                .Select(u => u.StaffID)
                .FirstOrDefaultAsync();
        }

        // Admin or Cafeteria Manager can create and edit checklists.
        private async Task<bool> CanManageAsync()
        {
            if (User.IsInRole("Admin")) return true;

            int? staffId = await GetStaffIdAsync();

            return staffId != null && await _context.StaffRoleAssignments.AnyAsync(a =>
                a.StaffID == staffId &&
                _context.StaffRoles.Any(r => r.RoleID == a.RoleID && r.RoleName == "Cafeteria Manager"));
        }
    }
}