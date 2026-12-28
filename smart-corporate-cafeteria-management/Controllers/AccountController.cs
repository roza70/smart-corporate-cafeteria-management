
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.ViewModels;

namespace smart_corporate_cafeteria_management.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;
        private readonly CafeteriaDbContext _db;

        private const long MaxProfilePhotoSize = 2 * 1024 * 1024;

        private readonly string[] _allowedExtensions =
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment,
            CafeteriaDbContext db)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _environment = environment;
            _db = db;
        }

        // GET: Login
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // POST: Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model,
            string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                model.Email,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                var user = await _userManager.FindByEmailAsync(model.Email);

                if (user == null)
                {
                    await _signInManager.SignOutAsync();
                    return RedirectToAction(nameof(Login));
                }

                // Force password change for temporary-password accounts
                if (user.MustChangePassword)
                {
                    return RedirectToAction(nameof(ChangePassword));
                }

                await SetLoginWelcomeAsync(user);

                if (!string.IsNullOrEmpty(returnUrl) &&
                    Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                return await RedirectToRoleDashboard(user);
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Your account is temporarily locked. Please try again later.");
            }
            else
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid email or password.");
            }

            return View(model);
        }

        // GET: Change Password
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> ChangePassword()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                await _signInManager.SignOutAsync();
                return RedirectToAction(nameof(Login));
            }

            if (!user.MustChangePassword)
            {
                return await RedirectToRoleDashboard(user);
            }

            return View(new ChangePasswordViewModel());
        }

        // POST: Change Password
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(
            ChangePasswordViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                await _signInManager.SignOutAsync();
                return RedirectToAction(nameof(Login));
            }

            if (!user.MustChangePassword)
            {
                return await RedirectToRoleDashboard(user);
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _userManager.ChangePasswordAsync(
                user,
                model.CurrentPassword,
                model.NewPassword);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                return View(model);
            }

            // Mark temporary password as changed
            user.MustChangePassword = false;

            var updateResult = await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                foreach (var error in updateResult.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                return View(model);
            }

            await _userManager.ResetAccessFailedCountAsync(user);

            // Refresh the login session
            await _signInManager.RefreshSignInAsync(user);

            TempData["SuccessMessage"] =
                "Your password has been changed successfully.";

            return await RedirectToRoleDashboard(user);
        }

        // ==========================================
        // PROFILE PHOTO MANAGEMENT
        // ==========================================

        // GET: Profile
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                await _signInManager.SignOutAsync();
                return RedirectToAction(nameof(Login));
            }

            ViewBag.ProfilePhotoPath = user.ProfilePhotoPath;

            return View();
        }

        // POST: Upload Profile Photo
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadProfilePhoto(
            IFormFile? profilePhoto)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                await _signInManager.SignOutAsync();
                return RedirectToAction(nameof(Login));
            }

            if (profilePhoto == null || profilePhoto.Length == 0)
            {
                TempData["ErrorMessage"] = "Please select a photo.";
                return RedirectToAction(nameof(Profile));
            }

            // Validate file size
            if (profilePhoto.Length > MaxProfilePhotoSize)
            {
                TempData["ErrorMessage"] =
                    "Profile photo cannot exceed 2 MB.";

                return RedirectToAction(nameof(Profile));
            }

            // Validate extension
            string extension = Path.GetExtension(
                profilePhoto.FileName).ToLowerInvariant();

            if (!_allowedExtensions.Contains(extension))
            {
                TempData["ErrorMessage"] =
                    "Only JPG, JPEG, PNG and WEBP images are allowed.";

                return RedirectToAction(nameof(Profile));
            }

            // Validate actual image signature
            bool validImage;

            using (var stream = profilePhoto.OpenReadStream())
            {
                byte[] header = new byte[12];

                int bytesRead = await stream.ReadAsync(
                    header.AsMemory(0, header.Length));

                validImage = IsValidImage(header, bytesRead, extension);
            }

            if (!validImage)
            {
                TempData["ErrorMessage"] =
                    "The uploaded file is not a valid image.";

                return RedirectToAction(nameof(Profile));
            }

            // Create upload directory
            string uploadFolder = Path.Combine(
                _environment.WebRootPath,
                "uploads",
                "profile-photos");

            Directory.CreateDirectory(uploadFolder);

            // Generate a unique server-side filename
            string fileName = Guid.NewGuid().ToString("N") + extension;

            string filePath = Path.Combine(uploadFolder, fileName);

            string relativePath =
                "/uploads/profile-photos/" + fileName;

            // Save new photo
            try
            {
                using (var fileStream = new FileStream(
                    filePath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None))
                {
                    await profilePhoto.CopyToAsync(fileStream);
                }
            }
            catch (IOException)
            {
                TempData["ErrorMessage"] =
                    "Unable to save the profile photo. Please try again.";

                return RedirectToAction(nameof(Profile));
            }

            // Keep the old photo path until database update succeeds
            string? oldPhotoPath = user.ProfilePhotoPath;

            user.ProfilePhotoPath = relativePath;

            var updateResult = await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                // Remove newly uploaded file if database update fails
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }

                TempData["ErrorMessage"] =
                    "Profile photo could not be updated.";

                return RedirectToAction(nameof(Profile));
            }

            // Delete previous photo only after successful update
            DeleteOldProfilePhoto(oldPhotoPath, uploadFolder);

            await _signInManager.RefreshSignInAsync(user);

            TempData["SuccessMessage"] =
                "Profile photo updated successfully.";

            return RedirectToAction(nameof(Profile));
        }

        // Validate image file signatures
        private static bool IsValidImage(
            byte[] header,
            int bytesRead,
            string extension)
        {
            if (extension == ".jpg" || extension == ".jpeg")
            {
                return bytesRead >= 3 &&
                       header[0] == 0xFF &&
                       header[1] == 0xD8 &&
                       header[2] == 0xFF;
            }

            if (extension == ".png")
            {
                byte[] pngSignature =
                {
                    0x89, 0x50, 0x4E, 0x47,
                    0x0D, 0x0A, 0x1A, 0x0A
                };

                return bytesRead >= 8 &&
                       header.AsSpan(0, 8).SequenceEqual(pngSignature);
            }

            if (extension == ".webp")
            {
                return bytesRead >= 12 &&
                       header[0] == 'R' &&
                       header[1] == 'I' &&
                       header[2] == 'F' &&
                       header[3] == 'F' &&
                       header[8] == 'W' &&
                       header[9] == 'E' &&
                       header[10] == 'B' &&
                       header[11] == 'P';
            }

            return false;
        }

        // Delete previous photo from our own upload folder only
        private static void DeleteOldProfilePhoto(
            string? oldPhotoPath,
            string uploadFolder)
        {
            if (string.IsNullOrWhiteSpace(oldPhotoPath))
                return;

            const string expectedPrefix =
                "/uploads/profile-photos/";

            if (!oldPhotoPath.StartsWith(
                expectedPrefix,
                StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string oldFileName = oldPhotoPath[
                expectedPrefix.Length..];

            // Only allow a simple filename
            if (string.IsNullOrWhiteSpace(oldFileName) ||
                oldFileName != Path.GetFileName(oldFileName))
            {
                return;
            }

            string oldFilePath = Path.Combine(
                uploadFolder,
                oldFileName);

            if (System.IO.File.Exists(oldFilePath))
            {
                System.IO.File.Delete(oldFilePath);
            }
        }

        // Redirect user according to Identity Role
        private async Task SetLoginWelcomeAsync(ApplicationUser user)
        {
            string? role = null;
            string? greeting = null;

            if (await _userManager.IsInRoleAsync(user, "Admin"))
            {
                role = "Admin";
                greeting = "Your kitchen garden is ready!";
            }
            else if (await _userManager.IsInRoleAsync(user, "Kitchen Staff"))
            {
                role = "Kitchen Staff";
                greeting = "Let's make something delicious!";
            }
            else if (await _userManager.IsInRoleAsync(user, "Employee"))
            {
                role = "Employee";
                greeting = "Have a delicious day!";
            }
            else if (await _userManager.IsInRoleAsync(user, "Procurement Staff"))
            {
                role = "Procurement Staff";
                greeting = "Let's keep our kitchen stocked!";
            }

            if (role is null || greeting is null) return;

            var displayName = await GetWelcomeDisplayNameAsync(user);
            var roleGreeting = role switch
            {
                "Employee" => "Hello, " + displayName + "! " + greeting,
                _ => "Welcome back, " + displayName + "! " + greeting
            };

            TempData["CuteLoginWelcome"] = JsonSerializer.Serialize(new LoginWelcomeViewModel
            {
                DisplayName = displayName,
                Role = role,
                Greeting = roleGreeting,
                Nonce = Guid.NewGuid().ToString("N")
            });
        }

        private async Task<string> GetWelcomeDisplayNameAsync(ApplicationUser user)
        {
            if (user.EmployeeId is int employeeId)
            {
                var employeeName = await _db.Employees.AsNoTracking()
                    .Where(employee => employee.EmployeeId == employeeId)
                    .Select(employee => employee.EmployeeName)
                    .FirstOrDefaultAsync();
                if (!string.IsNullOrWhiteSpace(employeeName)) return employeeName.Trim();
            }

            if (user.StaffID is int staffId)
            {
                var staffName = await _db.CafeteriaStaff.AsNoTracking()
                    .Where(staff => staff.StaffID == staffId)
                    .Select(staff => staff.StaffName)
                    .FirstOrDefaultAsync();
                if (!string.IsNullOrWhiteSpace(staffName)) return staffName.Trim();
            }

            var fallback = (user.UserName ?? user.Email ?? string.Empty).Trim();
            var at = fallback.IndexOf('@');
            if (at > 0) fallback = fallback[..at];
            fallback = fallback.Replace('.', ' ').Replace('_', ' ').Replace('-', ' ').Trim();
            return string.IsNullOrWhiteSpace(fallback) ? "there" : fallback;
        }

        private async Task<IActionResult> RedirectToRoleDashboard(
            ApplicationUser user)
        {
            if (await _userManager.IsInRoleAsync(user, "Admin"))
            {
                return RedirectToAction("Index", "Dashboard");
            }

            if (await _userManager.IsInRoleAsync(user, "Kitchen Staff"))
            {
                return RedirectToAction("Index", "KitchenStaff");
            }

            if (await _userManager.IsInRoleAsync(user, "Employee"))
            {
                return RedirectToAction("Index", "EmployeeDashboard");
            }

            if (await _userManager.IsInRoleAsync(user, "Procurement Staff"))
            {
                return RedirectToAction("Index", "ProcurementStaff");
            }

            await _signInManager.SignOutAsync();

            return RedirectToAction(nameof(AccessDenied));
        }

        // POST: Logout
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction(nameof(Login));
        }

        // GET: Access Denied
        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
