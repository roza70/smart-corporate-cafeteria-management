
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
        // EMPLOYEE + STAFF + ADMIN
        // =====================================

        [HttpGet]
        [Authorize(Roles = FeedbackRoles)]
        public async Task<IActionResult> Create(int? collectionId = null)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null)
                return Challenge();

            if (User.IsInRole("Employee"))
            {
                if (currentUser.EmployeeId == null || collectionId == null)
                    return Forbid();

                int employeeId = currentUser.EmployeeId.Value;

                var collection = await _context.MealCollections
                    .FirstOrDefaultAsync(m =>
                        m.CollectionID == collectionId.Value &&
                        m.EmployeeID == employeeId &&
                        m.Status == "Approved");

                if (collection == null)
                    return NotFound();

                bool alreadySubmitted = await _context.EmployeeFeedbacks
                    .AnyAsync(f => f.CollectionID == collectionId.Value);

                if (alreadySubmitted)
                {
                    TempData["Message"] =
                        "You have already submitted feedback for this meal.";

                    return RedirectToAction(nameof(MyFeedback));
                }

                return View(new EmployeeFeedback
                {
                    CollectionID = collectionId.Value
                });
            }

            return View(new EmployeeFeedback
            {
                MealDate = DateTime.Today
            });
        }

        // =====================================
        // SAVE FEEDBACK
        // EMPLOYEE + STAFF + ADMIN
        // =====================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = FeedbackRoles)]
        public async Task<IActionResult> Create(EmployeeFeedback feedback)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null)
                return Challenge();

            bool isEmployee = User.IsInRole("Employee");

            ModelState.Remove(nameof(feedback.FeedbackId));
            ModelState.Remove(nameof(feedback.UserId));
            ModelState.Remove(nameof(feedback.User));
            ModelState.Remove(nameof(feedback.MealCollection));
            ModelState.Remove(nameof(feedback.SubmittedAt));

            if (isEmployee)
            {
                if (currentUser.EmployeeId == null ||
                    feedback.CollectionID == null)
                {
                    return Forbid();
                }

                int employeeId = currentUser.EmployeeId.Value;
                int collectionId = feedback.CollectionID.Value;

                var collection = await _context.MealCollections
                    .FirstOrDefaultAsync(m =>
                        m.CollectionID == collectionId &&
                        m.EmployeeID == employeeId &&
                        m.Status == "Approved");

                if (collection == null)
                    return NotFound();

                bool alreadySubmitted = await _context.EmployeeFeedbacks
                    .AnyAsync(f => f.CollectionID == collectionId);

                if (alreadySubmitted)
                {
                    TempData["Message"] =
                        "Feedback has already been submitted.";

                    return RedirectToAction(nameof(MyFeedback));
                }
            }
            else
            {
                feedback.CollectionID = null;

                ModelState.Remove(nameof(feedback.CollectionID));

                if (!feedback.MealDate.HasValue)
                {
                    ModelState.AddModelError(
                        nameof(feedback.MealDate),
                        "Please select the lunch date you are reviewing.");
                }
            }

            if (!ModelState.IsValid)
                return View(feedback);

            var newFeedback = new EmployeeFeedback
            {
                CollectionID = isEmployee
                    ? feedback.CollectionID
                    : null,

                UserId = currentUser.Id,

                Rating = feedback.Rating,

                Comments = feedback.Comments?.Trim(),

                // Staff/Admin feedback saves the selected lunch date.
                // Employee feedback remains linked to MealCollection.
                MealDate = isEmployee
                    ? null
                    : feedback.MealDate?.Date,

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
                TempData["Message"] =
                    "Feedback could not be submitted. Please try again.";
            }

            return RedirectToAction(nameof(MyFeedback));
        }

        // =====================================
        // MY FEEDBACK
        // EMPLOYEE + STAFF + ADMIN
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
        // COMMUNITY FEEDBACK FEED
        // ALL AUTHENTICATED USERS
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

            // LOAD EMPLOYEE NAMES

            var employeeIds = users
                .Where(u => u.EmployeeId != null)
                .Select(u => u.EmployeeId!.Value)
                .Distinct()
                .ToList();

            var employeeNames = await _context.Employees
                .AsNoTracking()
                .Where(e => employeeIds.Contains(e.EmployeeId))
                .ToDictionaryAsync(
                    e => e.EmployeeId,
                    e => e.EmployeeName
                );

            // LOAD STAFF NAMES

            var staffIds = users
                .Where(u => u.StaffID != null)
                .Select(u => u.StaffID!.Value)
                .Distinct()
                .ToList();

            var staffNames = await _context.Set<CafeteriaStaff>()
                .AsNoTracking()
                .Where(s => staffIds.Contains(s.StaffID))
                .ToDictionaryAsync(
                    s => s.StaffID,
                    s => s.StaffName
                );

            // PREPARE DISPLAY NAMES AND PHOTOS

            var userDisplayNames = new Dictionary<string, string>();
            var userProfilePhotos = new Dictionary<string, string?>();

            foreach (var user in users)
            {
                string displayName =
                    user.UserName ?? user.Email ?? "Community Member";

                if (user.EmployeeId != null &&
                    employeeNames.TryGetValue(
                        user.EmployeeId.Value,
                        out var employeeName))
                {
                    displayName = employeeName;
                }
                else if (user.StaffID != null &&
                         staffNames.TryGetValue(
                             user.StaffID.Value,
                             out var staffName))
                {
                    displayName = staffName;
                }

                userDisplayNames[user.Id] = displayName;

                userProfilePhotos[user.Id] = user.ProfilePhotoPath;
            }

            // LOAD IDENTITY ROLES

            var userRoles = new Dictionary<string, string>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);

                userRoles[user.Id] = roles.Any()
                    ? string.Join(", ", roles)
                    : "Community Member";
            }

            // LEGACY EMPLOYEE PROFILE PHOTOS

            var profilePhotos = await _userManager.Users
                .AsNoTracking()
                .Where(u =>
                    u.EmployeeId != null &&
                    u.ProfilePhotoPath != null)
                .GroupBy(u => u.EmployeeId!.Value)
                .Select(g => new
                {
                    EmployeeId = g.Key,
                    ProfilePhotoPath = g
                        .Select(u => u.ProfilePhotoPath)
                        .FirstOrDefault()
                })
                .ToDictionaryAsync(
                    u => u.EmployeeId,
                    u => u.ProfilePhotoPath
                );

            ViewBag.UserDisplayNames = userDisplayNames;
            ViewBag.UserRoles = userRoles;
            ViewBag.UserProfilePhotos = userProfilePhotos;
            ViewBag.ProfilePhotos = profilePhotos;

            return View(feedbacks);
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
                .FirstOrDefaultAsync(f =>
                    f.FeedbackId == id);

            if (feedback == null)
                return NotFound();

            return View(feedback);
        }
    }
}
