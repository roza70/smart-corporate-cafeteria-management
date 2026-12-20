
using System;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.Services;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Procurement Staff")]
    public class PaymentController : Controller
    {
        private readonly CafeteriaDbContext _context;
        private readonly SslCommerzService _sslCommerzService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<PaymentController> _logger;

        public PaymentController(
            CafeteriaDbContext context,
            SslCommerzService sslCommerzService,
            UserManager<ApplicationUser> userManager,
            ILogger<PaymentController> logger)
        {
            _context = context;
            _sslCommerzService = sslCommerzService;
            _userManager = userManager;
            _logger = logger;
        }

        // ==========================================
        // 1. INITIATE PAYMENT
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Pay(int id)
        {
            _logger.LogInformation(
                "===== PAYMENT INITIATION STARTED. Purchase ID: {PurchaseId} =====",
                id);

            var purchase = await _context.GroceryPurchases
                .FirstOrDefaultAsync(p => p.PurchaseId == id);

            if (purchase == null)
            {
                _logger.LogWarning(
                    "Payment stopped: Purchase {PurchaseId} not found.",
                    id);

                TempData["ErrorMessage"] = "Purchase not found.";

                return RedirectToAction("Index", "GroceryPurchase");
            }

            if (purchase.TotalAmount <= 0)
            {
                _logger.LogWarning(
                    "Payment stopped: Invalid amount for purchase {PurchaseId}.",
                    id);

                TempData["ErrorMessage"] = "Invalid purchase amount.";

                return RedirectToAction(
                    "Details", "GroceryPurchase", new { id });
            }

            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null)
            {
                _logger.LogWarning(
                    "Payment stopped: Current user not found.");

                return Challenge();
            }

            bool alreadyPaid = await _context.PurchasePayments
                .AnyAsync(p =>
                    p.PurchaseId == id &&
                    p.Status == "Paid");

            if (alreadyPaid)
            {
                _logger.LogWarning(
                    "Payment stopped: Purchase {PurchaseId} already paid.",
                    id);

                TempData["ErrorMessage"] =
                    "This purchase has already been paid.";

                return RedirectToAction(
                    "Details", "GroceryPurchase", new { id });
            }

            CafeteriaStaff? staff = null;

            if (currentUser.StaffID.HasValue)
            {
                staff = await _context.CafeteriaStaff
                    .FirstOrDefaultAsync(s =>
                        s.StaffID == currentUser.StaffID.Value);
            }

            string customerEmail =
                currentUser.Email ?? string.Empty;

            string customerPhone =
                staff?.PhoneNumber ??
                currentUser.PhoneNumber ??
                string.Empty;

            string customerName =
                currentUser.UserName ?? "Cafeteria User";

            if (string.IsNullOrWhiteSpace(customerEmail))
            {
                TempData["ErrorMessage"] =
                    "Your account email is required for payment.";

                return RedirectToAction(
                    "Details", "GroceryPurchase", new { id });
            }

            if (string.IsNullOrWhiteSpace(customerPhone))
            {
                TempData["ErrorMessage"] =
                    "Your phone number is required for payment.";

                return RedirectToAction(
                    "Details", "GroceryPurchase", new { id });
            }

            string merchantTransactionId =
                "CAF-" +
                DateTime.UtcNow.ToString("yyyyMMddHHmmss") +
                "-" +
                Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

            var payment = new PurchasePayment
            {
                PurchaseId = purchase.PurchaseId,
                Amount = purchase.TotalAmount,
                MerchantTransactionId = merchantTransactionId,
                Status = "Pending",
                PaymentMethod = "SSLCommerz",
                CreatedAt = DateTime.Now,
                InitiatedByUserId = currentUser.Id
            };

            _context.PurchasePayments.Add(payment);

            await _context.SaveChangesAsync();

            var paymentRequest = new SslCommerzPaymentRequest
            {
                PurchaseId = purchase.PurchaseId,
                Amount = purchase.TotalAmount,
                TransactionId = merchantTransactionId,
                ProductName = "Corporate Cafeteria Grocery Purchase",
                CustomerName = customerName,
                CustomerEmail = customerEmail,
                CustomerPhone = customerPhone,
                CustomerAddress = "Dhaka",
                CustomerCity = "Dhaka"
            };

            // DEBUG: Confirm service call is starting.

            _logger.LogInformation(
                "Calling SSLCOMMERZ service. Purchase ID: {PurchaseId}, Payment ID: {PaymentId}",
                purchase.PurchaseId,
                payment.PurchasePaymentId);

            SslCommerzPaymentResult result;

            try
            {
                result =
                    await _sslCommerzService.InitiatePaymentAsync(
                        paymentRequest);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error during SSLCOMMERZ initiation for Purchase ID: {PurchaseId}",
                    id);

                payment.Status = "Failed";
                await _context.SaveChangesAsync();

                TempData["ErrorMessage"] =
                    "An unexpected error occurred while initiating payment.";

                return RedirectToAction(
                    "Details", "GroceryPurchase", new { id });
            }

            // DEBUG: Confirm service response.

            _logger.LogInformation(
                "SSLCOMMERZ service returned. Success: {Success}",
                result.Success);

            if (!result.Success ||
                string.IsNullOrWhiteSpace(result.GatewayPageUrl))
            {
                _logger.LogWarning(
                    "SSLCOMMERZ initiation failed. Reason: {ErrorMessage}",
                    result.ErrorMessage);

                payment.Status = "Failed";

                await _context.SaveChangesAsync();

                TempData["ErrorMessage"] =
                    result.ErrorMessage ??
                    "Unable to initiate payment.";

                return RedirectToAction(
                    "Details", "GroceryPurchase", new { id });
            }

            if (!Uri.TryCreate(
                    result.GatewayPageUrl,
                    UriKind.Absolute,
                    out var gatewayUri) ||
                gatewayUri.Scheme != Uri.UriSchemeHttps)
            {
                _logger.LogWarning(
                    "SSLCOMMERZ returned an invalid gateway URL.");

                payment.Status = "Failed";

                await _context.SaveChangesAsync();

                TempData["ErrorMessage"] =
                    "Invalid payment gateway URL.";

                return RedirectToAction(
                    "Details", "GroceryPurchase", new { id });
            }

            _logger.LogInformation(
                "Payment initiation successful. Redirecting to SSLCOMMERZ.");

            return Redirect(result.GatewayPageUrl);
        }

        // ==========================================
        // 2. CHECK GATEWAY CALLBACK STATUS
        // ==========================================

        private bool IsSuccessfulGatewayStatus(string? status)
        {
            return string.Equals(
                       status,
                       "VALID",
                       StringComparison.OrdinalIgnoreCase)
                   ||
                   string.Equals(
                       status,
                       "VALIDATED",
                       StringComparison.OrdinalIgnoreCase);
        }

        // ==========================================
        // 3. COMMON PAYMENT VALIDATION
        // ==========================================

        private async Task<SslCommerzValidationResult?> ValidatePaymentAsync(
            PurchasePayment payment,
            string validationId)
        {
            if (string.IsNullOrWhiteSpace(validationId))
            {
                return null;
            }

            var validation =
                await _sslCommerzService.ValidatePaymentAsync(
                    validationId);

            if (!validation.IsValid)
            {
                _logger.LogWarning(
                    "Payment validation failed.");

                return null;
            }

            if (!string.Equals(
                    validation.ValidationId,
                    validationId,
                    StringComparison.Ordinal))
            {
                return null;
            }

            if (!string.Equals(
                    validation.TransactionId,
                    payment.MerchantTransactionId,
                    StringComparison.Ordinal))
            {
                return null;
            }

            if (!validation.Amount.HasValue ||
                validation.Amount.Value != payment.Amount)
            {
                return null;
            }

            if (!string.Equals(
                    validation.Currency,
                    "BDT",
                    StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return validation;
        }

        // ==========================================
        // 4. RECORD VERIFIED PAYMENT SAFELY
        // ==========================================

        private async Task<bool> RecordVerifiedPaymentAsync(
            int paymentId,
            SslCommerzValidationResult validation)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                var payment = await _context.PurchasePayments
                    .FirstOrDefaultAsync(p =>
                        p.PurchasePaymentId == paymentId);

                if (payment == null)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                if (payment.Status == "Paid")
                {
                    await transaction.CommitAsync();
                    return true;
                }

                if (!string.Equals(
                        validation.TransactionId,
                        payment.MerchantTransactionId,
                        StringComparison.Ordinal))
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                if (!validation.Amount.HasValue ||
                    validation.Amount.Value != payment.Amount)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                if (!string.Equals(
                        validation.Currency,
                        "BDT",
                        StringComparison.OrdinalIgnoreCase))
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                if (!validation.IsValid)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                payment.Status = "Paid";
                payment.PaymentDate = DateTime.Now;
                payment.GatewayTransactionId =
                    validation.BankTransactionId;

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                _logger.LogInformation(
                    "Verified payment successfully recorded. Payment ID: {PaymentId}",
                    paymentId);

                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // ==========================================
        // 5. SUCCESS CALLBACK
        // ==========================================

        [AllowAnonymous]
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> Success(
            string tran_id,
            string val_id,
            string status)
        {
            if (string.IsNullOrWhiteSpace(tran_id))
            {
                return BadRequest("Transaction ID is missing.");
            }

            var payment = await _context.PurchasePayments
                .AsNoTracking()
                .FirstOrDefaultAsync(p =>
                    p.MerchantTransactionId == tran_id);

            if (payment == null)
            {
                return NotFound("Payment transaction not found.");
            }

            if (payment.Status == "Paid")
            {
                TempData["SuccessMessage"] =
                    "This payment has already been verified.";

                return RedirectToAction(
                    "Details", "GroceryPurchase",
                    new { id = payment.PurchaseId });
            }

            if (!IsSuccessfulGatewayStatus(status))
            {
                TempData["ErrorMessage"] =
                    "Gateway did not report a successful payment.";

                return RedirectToAction(
                    "Details", "GroceryPurchase",
                    new { id = payment.PurchaseId });
            }

            if (string.IsNullOrWhiteSpace(val_id))
            {
                TempData["ErrorMessage"] =
                    "Payment validation ID is missing.";

                return RedirectToAction(
                    "Details", "GroceryPurchase",
                    new { id = payment.PurchaseId });
            }

            var validation =
                await ValidatePaymentAsync(payment, val_id);

            if (validation == null)
            {
                TempData["ErrorMessage"] =
                    "Payment verification failed. Please contact Admin.";

                return RedirectToAction(
                    "Details", "GroceryPurchase",
                    new { id = payment.PurchaseId });
            }

            bool recorded = await RecordVerifiedPaymentAsync(
                payment.PurchasePaymentId,
                validation);

            if (!recorded)
            {
                TempData["ErrorMessage"] =
                    "Payment could not be recorded. Please contact Admin.";

                return RedirectToAction(
                    "Details", "GroceryPurchase",
                    new { id = payment.PurchaseId });
            }

            TempData["SuccessMessage"] =
                "Payment successfully verified and recorded.";

            return RedirectToAction(
                "Details", "GroceryPurchase",
                new { id = payment.PurchaseId });
        }

        // ==========================================
        // 6. FAILURE CALLBACK
        // ==========================================

        [AllowAnonymous]
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> Fail(
            string tran_id,
            string status)
        {
            if (string.IsNullOrWhiteSpace(tran_id))
            {
                return BadRequest("Transaction ID is missing.");
            }

            var payment = await _context.PurchasePayments
                .FirstOrDefaultAsync(p =>
                    p.MerchantTransactionId == tran_id);

            if (payment == null)
            {
                return NotFound("Payment transaction not found.");
            }

            TempData["ErrorMessage"] =
                payment.Status == "Paid"
                    ? "This payment has already been verified."
                    : "Payment was unsuccessful or could not be completed.";

            return RedirectToAction(
                "Details", "GroceryPurchase",
                new { id = payment.PurchaseId });
        }

        // ==========================================
        // 7. CANCEL CALLBACK
        // ==========================================

        [AllowAnonymous]
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> Cancel(
            string tran_id,
            string status)
        {
            if (string.IsNullOrWhiteSpace(tran_id))
            {
                return BadRequest("Transaction ID is missing.");
            }

            var payment = await _context.PurchasePayments
                .FirstOrDefaultAsync(p =>
                    p.MerchantTransactionId == tran_id);

            if (payment == null)
            {
                return NotFound("Payment transaction not found.");
            }

            TempData["ErrorMessage"] =
                payment.Status == "Paid"
                    ? "This payment has already been verified."
                    : "Payment process was cancelled.";

            return RedirectToAction(
                "Details", "GroceryPurchase",
                new { id = payment.PurchaseId });
        }

        // ==========================================
        // 8. SSLCOMMERZ IPN NOTIFICATION
        // ==========================================

        [AllowAnonymous]
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> IPN(
            string tran_id,
            string val_id,
            string status)
        {
            if (string.IsNullOrWhiteSpace(tran_id))
            {
                return BadRequest("Transaction ID is missing.");
            }

            var payment = await _context.PurchasePayments
                .AsNoTracking()
                .FirstOrDefaultAsync(p =>
                    p.MerchantTransactionId == tran_id);

            if (payment == null)
            {
                return NotFound("Payment transaction not found.");
            }

            if (payment.Status == "Paid")
            {
                return Ok("Payment already verified.");
            }

            if (!IsSuccessfulGatewayStatus(status))
            {
                return BadRequest(
                    "Gateway did not report a successful payment.");
            }

            if (string.IsNullOrWhiteSpace(val_id))
            {
                return BadRequest("Validation ID is missing.");
            }

            var validation =
                await ValidatePaymentAsync(payment, val_id);

            if (validation == null)
            {
                return BadRequest(
                    "Gateway payment validation failed.");
            }

            bool recorded = await RecordVerifiedPaymentAsync(
                payment.PurchasePaymentId,
                validation);

            if (!recorded)
            {
                return BadRequest(
                    "Payment could not be recorded.");
            }

            return Ok("Payment successfully verified.");
        }

        // ==========================================
        // 9. PAYMENT HISTORY
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var payments = await _context.PurchasePayments
                .AsNoTracking()
                .Include(p => p.GroceryPurchase)
                .Include(p => p.InitiatedByUser)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return View(payments);
        }

        // ==========================================
        // 10. PAYMENT DETAILS
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var payment = await _context.PurchasePayments
                .AsNoTracking()
                .Include(p => p.GroceryPurchase)
                .Include(p => p.InitiatedByUser)
                .FirstOrDefaultAsync(p =>
                    p.PurchasePaymentId == id);

            if (payment == null)
            {
                return NotFound();
            }

            return View(payment);
        }
    }
}
