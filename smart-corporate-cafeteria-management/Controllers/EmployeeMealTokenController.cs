
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QRCoder;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.ViewModels;

namespace smart_corporate_cafeteria_management.Controllers
{
    public class EmployeeMealTokenController : Controller
    {
        private readonly CafeteriaDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public EmployeeMealTokenController(
            CafeteriaDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // =====================================
        // DISPLAY TOKEN REQUEST PAGE
        // =====================================

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Index()
        {
            return View(new MealTokenRequestViewModel());
        }

        // =====================================
        // REQUEST TOKEN USING EMPLOYEE LOGIN
        // =====================================

        [Authorize(Roles = "Employee")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestUsingLogin()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || user.EmployeeId == null)
            {
                TempData["Message"] =
                    "Your account is not linked to an employee profile.";

                TempData["Status"] = "Rejected";

                return RedirectToAction("Index");
            }

            return await GenerateOrShowToken(user.EmployeeId.Value);
        }

        // =====================================
        // REQUEST TOKEN USING MANUAL ENTRY
        // =====================================

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestUsingManualEntry(
            MealTokenRequestViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View("Index", model);
            }

            var employee = await _context.Employees
                .FirstOrDefaultAsync(e =>
                    e.EmployeeId == model.EmployeeID &&
                    e.EmployeeName == model.EmployeeName.Trim());

            if (employee == null)
            {
                TempData["Message"] =
                    "Employee information does not match our records.";

                TempData["Status"] = "Rejected";

                return RedirectToAction("Index");
            }

            return await GenerateOrShowToken(employee.EmployeeId);
        }

        // =====================================
        // GENERATE OR SHOW EXISTING TOKEN
        // =====================================

        private async Task<IActionResult> GenerateOrShowToken(
            int employeeId)
        {
            var today = DateTime.Today;

            var employee = await _context.Employees
                .FirstOrDefaultAsync(e =>
                    e.EmployeeId == employeeId);

            if (employee == null)
            {
                TempData["Message"] = "Employee not found!";
                TempData["Status"] = "Rejected";

                return RedirectToAction("Index");
            }

            // CHECK WHETHER LUNCH IS ALREADY COLLECTED

            var alreadyCollected = await _context.MealCollections
                .AnyAsync(m =>
                    m.EmployeeID == employeeId &&
                    m.CollectionDate == today);

            if (alreadyCollected)
            {
                TempData["Message"] =
                    "You have already collected your lunch today.";

                TempData["Status"] = "Rejected";

                return RedirectToAction("Index");
            }

            // CHECK EXISTING TOKEN

            var existingToken = await _context.MealTokens
                .FirstOrDefaultAsync(t =>
                    t.EmployeeID == employeeId &&
                    t.TokenDate == today);

            if (existingToken != null)
            {
                if (existingToken.Status != "Active")
                {
                    TempData["Message"] =
                        "Your token is no longer active. Please contact cafeteria staff.";

                    TempData["Status"] = "Rejected";

                    return RedirectToAction("Index");
                }

                // FIRST TOKEN VIEW - CELEBRATION

                if (!existingToken.CelebrationShown)
                {
                    existingToken.CelebrationShown = true;

                    await _context.SaveChangesAsync();

                    ViewBag.IsNewToken = true;
                }
                else
                {
                    ViewBag.IsNewToken = false;
                }

                return View("Token", existingToken);
            }

            // GENERATE NEW UNIQUE TOKEN

            var tokenNumber =
                $"TK-{today:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..12].ToUpper()}";

            var newToken = new MealToken
            {
                EmployeeID = employeeId,
                TokenNumber = tokenNumber,
                TokenDate = today,
                Status = "Active",
                GeneratedAt = DateTime.Now,

                CelebrationShown = true
            };

            _context.MealTokens.Add(newToken);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // HANDLE SIMULTANEOUS TOKEN REQUESTS

                _context.Entry(newToken).State =
                    EntityState.Detached;

                var existing = await _context.MealTokens
                    .FirstOrDefaultAsync(t =>
                        t.EmployeeID == employeeId &&
                        t.TokenDate == today);

                if (existing == null || existing.Status != "Active")
                {
                    TempData["Message"] =
                        "Token generation failed. Please try again.";

                    TempData["Status"] = "Rejected";

                    return RedirectToAction("Index");
                }

                // FIRST VIEW OF EXISTING TOKEN

                if (!existing.CelebrationShown)
                {
                    existing.CelebrationShown = true;

                    await _context.SaveChangesAsync();

                    ViewBag.IsNewToken = true;
                }
                else
                {
                    ViewBag.IsNewToken = false;
                }

                return View("Token", existing);
            }

            // NEW TOKEN CREATED - CONFETTI

            ViewBag.IsNewToken = true;

            return View("Token", newToken);
        }

        // =====================================
        // DISPLAY COMMON QR CODE PAGE
        // ADMIN ONLY
        // =====================================

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult CommonQrCode()
        {
            return View();
        }

        // =====================================
        // DISPLAY COMMON QR CODE IMAGE
        // ADMIN ONLY
        // =====================================

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult CommonQrCodeImage()
        {
            var tokenRequestUrl = Url.Action(
                "Index",
                "EmployeeMealToken",
                null,
                Request.Scheme
            );

            if (string.IsNullOrEmpty(tokenRequestUrl))
            {
                return BadRequest(
                    "Unable to generate QR Code URL."
                );
            }

            using var qrGenerator = new QRCodeGenerator();

            using var qrCodeData = qrGenerator.CreateQrCode(
                tokenRequestUrl,
                QRCodeGenerator.ECCLevel.Q
            );

            var qrCode = new PngByteQRCode(qrCodeData);

            byte[] qrCodeImage = qrCode.GetGraphic(20);

            return File(qrCodeImage, "image/png");
        }

        // =====================================
        // DOWNLOAD COMMON QR CODE IMAGE
        // ADMIN ONLY
        // =====================================

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult DownloadCommonQrCode()
        {
            var tokenRequestUrl = Url.Action(
                "Index",
                "EmployeeMealToken",
                null,
                Request.Scheme
            );

            if (string.IsNullOrEmpty(tokenRequestUrl))
            {
                return BadRequest(
                    "Unable to generate QR Code URL."
                );
            }

            using var qrGenerator = new QRCodeGenerator();

            using var qrCodeData = qrGenerator.CreateQrCode(
                tokenRequestUrl,
                QRCodeGenerator.ECCLevel.Q
            );

            var qrCode = new PngByteQRCode(qrCodeData);

            byte[] qrCodeImage = qrCode.GetGraphic(20);

            return File(
                qrCodeImage,
                "image/png",
                "Cafeteria-Common-QR.png"
            );
        }
    }
}
