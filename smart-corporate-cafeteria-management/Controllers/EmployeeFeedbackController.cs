
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize]
    public class EmployeeFeedbackController : Controller
    {
        private readonly CafeteriaDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        private const string FeedbackRoles =
            "Employee,Kitchen Staff,Procurement Staff,Admin";

        public EmployeeFeedbackController(
            CafeteriaDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // =====================================
        // CREATE FEEDBACK
        // =====================================

        [HttpGet]
        [Authorize(Roles = FeedbackRoles)]
        public IActionResult Create()
        {
            return View(new EmployeeFeedback
            {
                MealDate = DateTime.Today
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = FeedbackRoles)]
        public async Task<IActionResult> Create(EmployeeFeedback feedback)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null)
                return Challenge();

            ModelState.Remove(nameof(feedback.FeedbackId));
            ModelState.Remove(nameof(feedback.UserId));
            ModelState.Remove(nameof(feedback.User));
            ModelState.Remove(nameof(feedback.MealCollection));
            ModelState.Remove(nameof(feedback.SubmittedAt));

            if (!feedback.MealDate.HasValue)
            {
                ModelState.AddModelError(
                    nameof(feedback.MealDate),
                    "Please select the lunch date you are reviewing.");
            }
            else if (feedback.MealDate.Value.Date > DateTime.Today)
            {
                ModelState.AddModelError(
                    nameof(feedback.MealDate),
                    "Future dates are not allowed for feedback.");
            }

            if (!ModelState.IsValid)
                return View(feedback);

            var newFeedback = new EmployeeFeedback
            {
                CollectionID = null,
                UserId = currentUser.Id,
                MealDate = feedback.MealDate.Value.Date,
                Rating = feedback.Rating,
                Comments = feedback.Comments?.Trim(),
                SubmittedAt = DateTime.Now
            };

            _context.EmployeeFeedbacks.Add(newFeedback);

            try
            {
                await _context.SaveChangesAsync();

                TempData["Message"] =
                    "Thank you! Your feedback has been submitted successfully.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] =
                    "Feedback could not be submitted. Please try again.";
                return View(feedback);
            }

            return RedirectToAction(nameof(MyFeedback));
        }

        // =====================================
        // MY FEEDBACK
        // =====================================

        [HttpGet]
        [Authorize(Roles = FeedbackRoles)]
        public async Task<IActionResult> MyFeedback()
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null)
                return Challenge();

            var feedbacks = await _context.EmployeeFeedbacks
                .AsNoTracking()
                .Include(f => f.MealCollection)
                    .ThenInclude(m => m!.Employee)
                .Where(f =>
                    f.UserId == currentUser.Id ||
                    (currentUser.EmployeeId != null &&
                     f.MealCollection != null &&
                     f.MealCollection.EmployeeID == currentUser.EmployeeId))
                .OrderByDescending(f => f.SubmittedAt)
                .ToListAsync();

            return View(feedbacks);
        }

        // =====================================
        // COMMUNITY FEEDBACK
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var feedbacks = await _context.EmployeeFeedbacks
                .AsNoTracking()
                .Include(f => f.User)
                .Include(f => f.MealCollection)
                    .ThenInclude(m => m!.Employee)
                .OrderByDescending(f => f.SubmittedAt)
                .ToListAsync();

            var userIds = feedbacks
                .Where(f => !string.IsNullOrEmpty(f.UserId))
                .Select(f => f.UserId!)
                .Distinct()
                .ToList();

            var users = await _userManager.Users
                .AsNoTracking()
                .Where(u => userIds.Contains(u.Id))
                .ToListAsync();

            var employeeIds = users
                .Where(u => u.EmployeeId != null)
                .Select(u => u.EmployeeId!.Value)
                .Distinct()
                .ToList();

            var employeeNames = await _context.Employees
                .AsNoTracking()
                .Where(e => employeeIds.Contains(e.EmployeeId))
                .ToDictionaryAsync(e => e.EmployeeId, e => e.EmployeeName);

            var staffIds = users
                .Where(u => u.StaffID != null)
                .Select(u => u.StaffID!.Value)
                .Distinct()
                .ToList();

            var staffNames = await _context.Set<CafeteriaStaff>()
                .AsNoTracking()
                .Where(s => staffIds.Contains(s.StaffID))
                .ToDictionaryAsync(s => s.StaffID, s => s.StaffName);

            var userDisplayNames = new Dictionary<string, string>();
            var userProfilePhotos = new Dictionary<string, string?>();
            var userRoles = new Dictionary<string, string>();

            foreach (var user in users)
            {
                string displayName =
                    user.UserName ?? user.Email ?? "Community Member";

                if (user.EmployeeId != null &&
                    employeeNames.TryGetValue(user.EmployeeId.Value, out var employeeName))
                {
                    displayName = employeeName;
                }
                else if (user.StaffID != null &&
                         staffNames.TryGetValue(user.StaffID.Value, out var staffName))
                {
                    displayName = staffName;
                }

                userDisplayNames[user.Id] = displayName;
                userProfilePhotos[user.Id] = user.ProfilePhotoPath;

                var roles = await _userManager.GetRolesAsync(user);

                userRoles[user.Id] = roles.Any()
                    ? string.Join(", ", roles)
                    : "Community Member";
            }

            var profilePhotos = await _userManager.Users
                .AsNoTracking()
                .Where(u =>
                    u.EmployeeId != null &&
                    u.ProfilePhotoPath != null)
                .GroupBy(u => u.EmployeeId!.Value)
                .Select(g => new
                {
                    EmployeeId = g.Key,
                    ProfilePhotoPath = g.Select(u => u.ProfilePhotoPath).FirstOrDefault()
                })
                .ToDictionaryAsync(
                    u => u.EmployeeId,
                    u => u.ProfilePhotoPath);

            ViewBag.UserDisplayNames = userDisplayNames;
            ViewBag.UserRoles = userRoles;
            ViewBag.UserProfilePhotos = userProfilePhotos;
            ViewBag.ProfilePhotos = profilePhotos;

            return View(feedbacks);
        }

        // =====================================
        // EDIT FEEDBACK - GET
        // ONLY OWNER CAN EDIT
        // =====================================

        [HttpGet]
        [Authorize(Roles = FeedbackRoles)]
        public async Task<IActionResult> Edit(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null)
                return Challenge();

            var feedback = await _context.EmployeeFeedbacks
                .FirstOrDefaultAsync(f => f.FeedbackId == id);

            if (feedback == null)
                return NotFound();

            if (!CanEditFeedback(feedback, currentUser.Id))
                return Forbid();

            return View(feedback);
        }

        // =====================================
        // EDIT FEEDBACK - POST
        // ONLY OWNER CAN EDIT
        // =====================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = FeedbackRoles)]
        public async Task<IActionResult> Edit(
            int id,
            EmployeeFeedback model)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null)
                return Challenge();

            var feedback = await _context.EmployeeFeedbacks
                .FirstOrDefaultAsync(f => f.FeedbackId == id);

            if (feedback == null)
                return NotFound();

            if (!CanEditFeedback(feedback, currentUser.Id))
                return Forbid();

            ModelState.Remove(nameof(model.FeedbackId));
            ModelState.Remove(nameof(model.UserId));
            ModelState.Remove(nameof(model.User));
            ModelState.Remove(nameof(model.MealCollection));
            ModelState.Remove(nameof(model.SubmittedAt));
            ModelState.Remove(nameof(model.CollectionID));

            if (!model.MealDate.HasValue)
            {
                ModelState.AddModelError(
                    nameof(model.MealDate),
                    "Please select the lunch date.");
            }
            else if (model.MealDate.Value.Date > DateTime.Today)
            {
                ModelState.AddModelError(
                    nameof(model.MealDate),
                    "Future dates are not allowed for feedback.");
            }

            if (!ModelState.IsValid)
                return View(model);

            feedback.Rating = model.Rating;
            feedback.Comments = model.Comments?.Trim();
            feedback.MealDate = model.MealDate.Value.Date;

            try
            {
                await _context.SaveChangesAsync();

                TempData["Message"] = "Feedback updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(
                    "",
                    "Could not update feedback. Please try again.");

                return View(model);
            }
        }

        // =====================================
        // DELETE FEEDBACK - GET
        // OWNER OR ADMIN
        // =====================================

        [HttpGet]
        [Authorize(Roles = FeedbackRoles)]
        public async Task<IActionResult> Delete(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null)
                return Challenge();

            var feedback = await _context.EmployeeFeedbacks
                .AsNoTracking()
                .FirstOrDefaultAsync(f => f.FeedbackId == id);

            if (feedback == null)
                return NotFound();

            if (!CanDeleteFeedback(feedback, currentUser.Id))
                return Forbid();

            return View(feedback);
        }

        // =====================================
        // DELETE FEEDBACK - POST
        // OWNER OR ADMIN
        // =====================================

        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = FeedbackRoles)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null)
                return Challenge();

            var feedback = await _context.EmployeeFeedbacks
                .FirstOrDefaultAsync(f => f.FeedbackId == id);

            if (feedback == null)
                return NotFound();

            if (!CanDeleteFeedback(feedback, currentUser.Id))
                return Forbid();

            _context.EmployeeFeedbacks.Remove(feedback);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Feedback deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // ADMIN: FEEDBACK DETAILS
        // =====================================

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Details(int id)
        {
            var feedback = await _context.EmployeeFeedbacks
                .AsNoTracking()
                .Include(f => f.User)
                .Include(f => f.MealCollection)
                    .ThenInclude(m => m!.Employee)
                .FirstOrDefaultAsync(f => f.FeedbackId == id);

            if (feedback == null)
                return NotFound();

            return View(feedback);
        }

        // =====================================
        // PERMISSION CHECKS
        // =====================================

        private bool CanEditFeedback(
            EmployeeFeedback feedback,
            string currentUserId)
        {
            // Only feedback owner can edit.
            // Admin cannot edit another user's feedback.
            return feedback.UserId == currentUserId;
        }

        private bool CanDeleteFeedback(
            EmployeeFeedback feedback,
            string currentUserId)
        {
            // Owner or Admin can delete.
            return User.IsInRole("Admin") ||
                   feedback.UserId == currentUserId;
        }
    }
}
