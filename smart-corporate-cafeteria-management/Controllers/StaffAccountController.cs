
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
    public class StaffAccountController : Controller
    {
        private readonly CafeteriaDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public StaffAccountController(
            CafeteriaDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: StaffAccount/Index
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var users = await _context.Users
                .AsNoTracking()
                .Where(u => u.StaffID != null)
                .OrderBy(u => u.Email)
                .ToListAsync();

            var accountList = new List<StaffAccountViewModel>();

            foreach (var user in users)
            {
                var staff = await _context.CafeteriaStaff
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s =>
                        s.StaffID == user.StaffID);

                var assignments = await _context.StaffRoleAssignments
                    .AsNoTracking()
                    .Include(a => a.StaffRole)
                    .Where(a => a.StaffID == user.StaffID)
                    .ToListAsync();

                var roles = await _userManager.GetRolesAsync(user);

                bool isLocked =
                    user.LockoutEnd.HasValue &&
                    user.LockoutEnd.Value > DateTimeOffset.UtcNow;

                string designation =
                    assignments.Count == 1 &&
                    assignments[0].StaffRole != null
                        ? assignments[0].StaffRole.RoleName
                        : assignments.Count == 0
                            ? "Not Assigned"
                            : "Multiple Assignments";

                string accountStatus =
                    staff?.Status != true
                        ? "Inactive Staff"
                        : isLocked
                            ? "Locked"
                            : "Active";

                accountList.Add(new StaffAccountViewModel
                {
                    StaffID = user.StaffID ?? 0,
                    StaffName = staff?.StaffName ?? "Unknown",
                    Designation = designation,
                    LoginRole = string.Join(", ", roles),
                    AccountEmail = user.Email ?? "",
                    MustChangePassword = user.MustChangePassword,
                    IsAccountActive =
                        staff?.Status == true && !isLocked,
                    AccountStatus = accountStatus
                });
            }

            return View(accountList);
        }

        // GET: StaffAccount/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new StaffAccountViewModel();

            await LoadAvailableStaff(model);

            return View(model);
        }

        // POST: StaffAccount/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            StaffAccountViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadAvailableStaff(model);
                return View(model);
            }

            var staff = await _context.CafeteriaStaff
                .AsNoTracking()
                .FirstOrDefaultAsync(s =>
                    s.StaffID == model.StaffID && s.Status);

            if (staff == null)
            {
                ModelState.AddModelError(
                    "StaffID",
                    "Selected staff member is not available.");

                await LoadAvailableStaff(model);
                return View(model);
            }

            var existingAccount = await _context.Users
                .AnyAsync(u => u.StaffID == model.StaffID);

            if (existingAccount)
            {
                ModelState.AddModelError(
                    "StaffID",
                    "This staff member already has a login account.");

                await LoadAvailableStaff(model);
                return View(model);
            }

            var assignments = await _context.StaffRoleAssignments
                .AsNoTracking()
                .Include(a => a.StaffRole)
                .Where(a => a.StaffID == model.StaffID)
                .ToListAsync();

            if (assignments.Count != 1 ||
                assignments[0].StaffRole == null)
            {
                ModelState.AddModelError(
                    "StaffID",
                    "Staff must have exactly one designation before account creation.");

                await LoadAvailableStaff(model);
                return View(model);
            }

            var designation =
                assignments[0].StaffRole.RoleName.Trim();

            string? loginRole = designation switch
            {
                "Cafeteria Manager" => "Kitchen Staff",
                "Chef" => "Kitchen Staff",
                "Cook" => "Kitchen Staff",
                "Kitchen Assistant" => "Kitchen Staff",
                "Meal Collection Operator" => "Kitchen Staff",
                "Cleaner" => "Kitchen Staff",
                "Procurement Officer" => "Procurement Staff",
                _ => null
            };

            if (loginRole == null)
            {
                ModelState.AddModelError(
                    "StaffID",
                    "This designation is not eligible for a login account.");

                await LoadAvailableStaff(model);
                return View(model);
            }

            var existingEmail =
                await _userManager.FindByEmailAsync(model.Email);

            if (existingEmail != null)
            {
                ModelState.AddModelError(
                    "Email",
                    "An account with this email already exists.");

                await LoadAvailableStaff(model);
                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                EmailConfirmed = true,
                StaffID = model.StaffID,
                MustChangePassword = true
            };

            var result =
                await _userManager.CreateAsync(user, model.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                await LoadAvailableStaff(model);
                return View(model);
            }

            var roleResult =
                await _userManager.AddToRoleAsync(user, loginRole);

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                await LoadAvailableStaff(model);
                return View(model);
            }

            TempData["SuccessMessage"] =
                $"{designation} account created successfully. " +
                $"Login Role: {loginRole}. " +
                "Password change is required on first login.";

            return RedirectToAction(nameof(Index));
        }

        // GET: StaffAccount/ResetPassword
        [HttpGet]
        public async Task<IActionResult> ResetPassword(int staffId)
        {
            var user = await _userManager.Users
                .FirstOrDefaultAsync(u => u.StaffID == staffId);

            if (user == null)
            {
                TempData["ErrorMessage"] =
                    "No login account was found for this staff member.";

                return RedirectToAction(nameof(Index));
            }

            var model = new StaffPasswordResetViewModel
            {
                UserId = user.Id
            };

            ViewBag.StaffName = await _context.CafeteriaStaff
                .Where(s => s.StaffID == staffId)
                .Select(s => s.StaffName)
                .FirstOrDefaultAsync();

            ViewBag.StaffEmail = user.Email;

            return View(model);
        }

        // POST: StaffAccount/ResetPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(
            StaffPasswordResetViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var invalidUser =
                    await _userManager.FindByIdAsync(model.UserId);

                if (invalidUser == null || invalidUser.StaffID == null)
                {
                    return NotFound();
                }

                await LoadResetPasswordDetails(invalidUser);

                return View(model);
            }

            var user =
                await _userManager.FindByIdAsync(model.UserId);

            if (user == null || user.StaffID == null)
            {
                return NotFound();
            }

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

            user.MustChangePassword = true;

            var updateResult =
                await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                foreach (var error in updateResult.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                await LoadResetPasswordDetails(user);

                return View(model);
            }

            TempData["SuccessMessage"] =
                "Staff password reset successfully. " +
                "The staff member must change the temporary password at next login.";

            return RedirectToAction(nameof(Index));
        }

        // Load reset page information
        private async Task LoadResetPasswordDetails(
            ApplicationUser user)
        {
            ViewBag.StaffName = await _context.CafeteriaStaff
                .Where(s => s.StaffID == user.StaffID)
                .Select(s => s.StaffName)
                .FirstOrDefaultAsync();

            ViewBag.StaffEmail = user.Email;
        }

        // Load active staff members without login accounts
        private async Task LoadAvailableStaff(
            StaffAccountViewModel model)
        {
            var availableStaff = await _context.CafeteriaStaff
                .AsNoTracking()
                .Where(s =>
                    s.Status &&
                    !_context.Users.Any(u => u.StaffID == s.StaffID))
                .OrderBy(s => s.StaffName)
                .Select(s => new
                {
                    s.StaffID,
                    s.StaffName
                })
                .ToListAsync();

            model.AvailableStaff = availableStaff
                .Select(s => new SelectListItem
                {
                    Value = s.StaffID.ToString(),
                    Text = s.StaffName +
                           " (ID: " + s.StaffID + ")"
                })
                .ToList();
        }
    }
}
