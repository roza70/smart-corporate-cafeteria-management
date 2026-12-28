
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
        private readonly IExpenseManagementService _expenseManagementService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<PaymentController> _logger;

        public PaymentController(
            CafeteriaDbContext context,
            SslCommerzService sslCommerzService,
            IExpenseManagementService expenseManagementService,
            UserManager<ApplicationUser> userManager,
            ILogger<PaymentController> logger)
        {
            _context = context;
            _sslCommerzService = sslCommerzService;
            _expenseManagementService = expenseManagementService;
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
                "CAF-" + Guid.NewGuid().ToString("N").ToUpperInvariant();

            if (!_sslCommerzService.TryGetConfiguredPaymentMode(
                    out string paymentMode))
            {
                _logger.LogError(
                    "SSLCOMMERZ payment environment does not match its configured gateway BaseUrl.");
                TempData["ErrorMessage"] =
                    "Payment gateway environment is misconfigured. Please contact Admin.";
                return RedirectToAction(
                    "Details", "GroceryPurchase", new { id });
            }

            var payment = new PurchasePayment
            {
                PurchaseId = purchase.PurchaseId,
                Amount = purchase.TotalAmount,
                MerchantTransactionId = merchantTransactionId,
                Status = "Pending",
                PaymentMethod = "SSLCommerz",
                PaymentMode = paymentMode,
                CreatedAt = DateTime.UtcNow,
                InitiatedByUserId = currentUser.Id
            };

            // Serialize attempt creation so concurrent Pay requests cannot
            // both create a live payment for the same purchase.
            await using (var initiationTransaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable))
            {
                bool hasActivePayment = await _context.PurchasePayments
                    .AnyAsync(p =>
                        p.PurchaseId == id &&
                        (p.Status == "Pending" || p.Status == "Paid"));

                if (hasActivePayment)
                {
                    await initiationTransaction.RollbackAsync();
                    TempData["ErrorMessage"] =
                        "A payment is already pending or has been completed for this purchase.";
                    return RedirectToAction(
                        "Details", "GroceryPurchase", new { id });
                }

                _context.PurchasePayments.Add(payment);
                await _context.SaveChangesAsync();
                await initiationTransaction.CommitAsync();
            }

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
            SslCommerzValidationResult? validation)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                var payment = await _context.PurchasePayments
                    .FromSqlInterpolated(
                        $"SELECT * FROM [dbo].[PurchasePayment] WITH (UPDLOCK, ROWLOCK) WHERE [PurchasePaymentId] = {paymentId}")
                    .FirstOrDefaultAsync();

                if (payment == null)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                if (payment.Status == "Paid")
                {
                    var existingPaymentAllocation =
                        await _expenseManagementService
                            .EnsureVerifiedPurchasePaymentAllocationAsync(
                                payment.PurchasePaymentId);

                    if (!existingPaymentAllocation.Succeeded)
                    {
                        await transaction.RollbackAsync();
                        _logger.LogError(
                            "Verified payment {PaymentId} could not be reconciled with its expense allocation.",
                            paymentId);
                        return false;
                    }

                    await transaction.CommitAsync();
                    return true;
                }

                if (validation is null)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                bool anotherPaymentAlreadyPaid =
                    await _context.PurchasePayments.AnyAsync(p =>
                        p.PurchaseId == payment.PurchaseId &&
                        p.PurchasePaymentId != payment.PurchasePaymentId &&
                        p.Status == "Paid");

                if (anotherPaymentAlreadyPaid)
                {
                    await transaction.RollbackAsync();
                    _logger.LogCritical(
                        "A second verified gateway payment exists for purchase {PurchaseId}; payment {PaymentId} was not recorded as paid.",
                        payment.PurchaseId,
                        payment.PurchasePaymentId);
                    return false;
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
                payment.PaymentDate = DateTime.UtcNow;
                payment.GatewayTransactionId =
                    validation.BankTransactionId;

                await _context.SaveChangesAsync();

                var expenseAllocation = await _expenseManagementService
                    .EnsureVerifiedPurchasePaymentAllocationAsync(
                        payment.PurchasePaymentId);

                if (!expenseAllocation.Succeeded)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(
                        "Verified payment {PaymentId} could not be allocated to its expense.",
                        paymentId);
                    return false;
                }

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

        private static bool IsFailedGatewayStatus(string? status)
        {
            return string.Equals(status, "FAILED", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(status, "FAIL", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsCancelledGatewayStatus(string? status)
        {
            return string.Equals(status, "CANCELLED", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(status, "CANCELED", StringComparison.OrdinalIgnoreCase);
        }

        private async Task<PurchasePayment?> RecordUnsuccessfulCallbackAsync(
            string merchantTransactionId,
            string terminalStatus)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var payment = await _context.PurchasePayments
                .FirstOrDefaultAsync(p =>
                    p.MerchantTransactionId == merchantTransactionId);

            if (payment == null)
            {
                await transaction.RollbackAsync();
                return null;
            }

            // A late fail/cancel callback must never downgrade a paid row.
            if (payment.Status == "Pending")
            {
                payment.Status = terminalStatus;
                await _context.SaveChangesAsync();
            }

            await transaction.CommitAsync();
            return payment;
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
                bool reconciled = await RecordVerifiedPaymentAsync(
                    payment.PurchasePaymentId,
                    validation: null);

                if (!reconciled)
                {
                    TempData["ErrorMessage"] =
                        "The verified payment could not be reconciled with its expense. Please contact Admin.";
                    return RedirectToAction(
                        "Details", "GroceryPurchase",
                        new { id = payment.PurchaseId });
                }

                TempData["SuccessMessage"] =
                    "This payment has already been verified and its expense allocation is up to date.";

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

            if (!IsFailedGatewayStatus(status))
            {
                return BadRequest("Gateway failure status is invalid.");
            }

            var payment = await RecordUnsuccessfulCallbackAsync(
                tran_id,
                "Failed");

            if (payment == null)
            {
                return NotFound("Payment transaction not found.");
            }

            TempData[payment.Status == "Paid" ? "SuccessMessage" : "ErrorMessage"] =
                payment.Status == "Paid"
                    ? "This payment has already been verified."
                    : payment.Status == "Failed"
                        ? "Payment was unsuccessful or could not be completed."
                        : "Payment status was already finalized.";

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

            if (!IsCancelledGatewayStatus(status))
            {
                return BadRequest("Gateway cancellation status is invalid.");
            }

            var payment = await RecordUnsuccessfulCallbackAsync(
                tran_id,
                "Cancelled");

            if (payment == null)
            {
                return NotFound("Payment transaction not found.");
            }

            TempData[payment.Status == "Paid" ? "SuccessMessage" : "ErrorMessage"] =
                payment.Status == "Paid"
                    ? "This payment has already been verified."
                    : payment.Status == "Cancelled"
                        ? "Payment process was cancelled."
                        : "Payment status was already finalized.";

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
                bool reconciled = await RecordVerifiedPaymentAsync(
                    payment.PurchasePaymentId,
                    validation: null);

                return reconciled
                    ? Ok("Payment already verified and expense allocation is up to date.")
                    : BadRequest("Verified payment expense allocation could not be reconciled.");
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

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReconcileExpensePaymentAllocation(
            int id,
            CancellationToken cancellationToken)
        {
            var result = await _expenseManagementService
                .EnsureVerifiedPurchasePaymentAllocationAsync(
                    id,
                    cancellationToken);

            if (!result.Succeeded)
            {
                return BadRequest(new
                {
                    errors = result.Errors
                        .Select(error => error.ErrorMessage)
                        .ToArray()
                });
            }

            return Ok(new
            {
                expensePaymentId = result.EntityId,
                message = "Verified payment expense allocation is up to date."
            });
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
