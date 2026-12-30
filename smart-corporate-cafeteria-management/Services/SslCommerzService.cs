
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using smart_corporate_cafeteria_management.Configuration;

namespace smart_corporate_cafeteria_management.Services
{
    public class SslCommerzService
    {
        private readonly HttpClient _httpClient;
        private readonly SslCommerzSettings _settings;
        private readonly ILogger<SslCommerzService> _logger;

        private readonly bool _isDevelopment;

        public SslCommerzService(
            IHostEnvironment environment,
            HttpClient httpClient,
            IOptions<SslCommerzSettings> options,
            ILogger<SslCommerzService> logger)
        {
            _httpClient = httpClient;
            _settings = options.Value;
            _logger = logger;
            _isDevelopment = environment.IsDevelopment();
        }

        public bool TryGetConfiguredPaymentMode(out string paymentMode)
        {
            paymentMode = string.Empty;

            if (!TryGetGatewayBaseUri(out _))
            {
                return false;
            }

            paymentMode = _settings.PaymentEnvironment;
            return true;
        }

        // ==========================================
        // 1. INITIATE PAYMENT
        // ==========================================

        public async Task<SslCommerzPaymentResult> InitiatePaymentAsync(
            SslCommerzPaymentRequest request)
        {
            if (request == null)
            {
                return InitiationFailed("Payment request is missing.");
            }

            if (request.Amount <= 0 || request.Amount > 500000)
            {
                return InitiationFailed(
                    "Payment amount must be between 0.01 and 500000 BDT.");
            }

            if (request.PurchaseId <= 0)
            {
                return InitiationFailed("Invalid purchase ID.");
            }

            if (string.IsNullOrWhiteSpace(request.TransactionId))
            {
                return InitiationFailed("Transaction ID is missing.");
            }

            if (string.IsNullOrWhiteSpace(request.CustomerName) ||
                string.IsNullOrWhiteSpace(request.CustomerEmail) ||
                string.IsNullOrWhiteSpace(request.CustomerPhone))
            {
                return InitiationFailed(
                    "Customer name, email and phone are required.");
            }

            if (string.IsNullOrWhiteSpace(_settings.StoreId) ||
                string.IsNullOrWhiteSpace(_settings.StorePassword))
            {
                _logger.LogError(
                    "SSLCOMMERZ credentials are not configured.");

                return InitiationFailed(
                    "SSLCOMMERZ credentials are not configured.");
            }

            if (!TryGetGatewayBaseUri(out Uri? baseUri))
            {
                _logger.LogError(
                    "Invalid SSLCOMMERZ gateway BaseUrl configuration.");

                return InitiationFailed(
                    "Invalid SSLCOMMERZ gateway configuration.");
            }

            if (!IsValidHttpsUrl(_settings.SuccessUrl) ||
                !IsValidHttpsUrl(_settings.FailUrl) ||
                !IsValidHttpsUrl(_settings.CancelUrl) ||
                !IsValidHttpsUrl(_settings.IpnUrl))
            {
                return InitiationFailed(
                    "All payment callback URLs must use configured HTTPS endpoints.");
            }

            var paymentData = new Dictionary<string, string>
            {
                ["store_id"] = _settings.StoreId,
                ["store_passwd"] = _settings.StorePassword,

                ["total_amount"] = request.Amount.ToString(
                    "0.00",
                    CultureInfo.InvariantCulture),

                ["currency"] = "BDT",
                ["tran_id"] = request.TransactionId,

                ["success_url"] = _settings.SuccessUrl,
                ["fail_url"] = _settings.FailUrl,
                ["cancel_url"] = _settings.CancelUrl,

                ["shipping_method"] = "NO",
                ["product_name"] = string.IsNullOrWhiteSpace(
                    request.ProductName)
                        ? "Grocery Purchase"
                        : request.ProductName,

                ["product_category"] = "Grocery Purchase",
                ["product_profile"] = "general",

                ["cus_name"] = request.CustomerName,
                ["cus_email"] = request.CustomerEmail,
                ["cus_add1"] = request.CustomerAddress,
                ["cus_city"] = request.CustomerCity,
                ["cus_country"] = "Bangladesh",
                ["cus_phone"] = request.CustomerPhone,

                ["value_a"] = request.PurchaseId.ToString(
                    CultureInfo.InvariantCulture)
            };

            paymentData["ipn_url"] = _settings.IpnUrl;

            try
            {
                Uri endpoint = new Uri(
                    baseUri!,
                    "gwprocess/v4/api.php");

                using var content =
                    new FormUrlEncodedContent(paymentData);

                using HttpResponseMessage response =
                    await _httpClient.PostAsync(endpoint, content);

                string responseBody =
                    await response.Content.ReadAsStringAsync();

                _logger.LogInformation(
                    "SSLCOMMERZ initiation HTTP status: {StatusCode}",
                    (int)response.StatusCode);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "SSLCOMMERZ initiation failed with HTTP status {StatusCode}.",
                        (int)response.StatusCode);

                    return InitiationFailed(
                        "Gateway request failed. HTTP status: " +
                        (int)response.StatusCode);
                }

                using JsonDocument jsonDocument =
                    JsonDocument.Parse(responseBody);

                JsonElement root = jsonDocument.RootElement;

                if (root.ValueKind != JsonValueKind.Object)
                {
                    _logger.LogWarning(
                        "SSLCOMMERZ returned an unexpected JSON structure.");

                    return InitiationFailed(
                        "Invalid response received from SSLCOMMERZ.");
                }

                string status = ReadString(root, "status");
                string gatewayPageUrl =
                    ReadString(root, "GatewayPageURL");

                string failedReason =
                    ReadString(root, "failedreason");

                _logger.LogInformation(
                    "SSLCOMMERZ gateway status: {GatewayStatus}",
                    status);

                if (!string.IsNullOrWhiteSpace(failedReason))
                {
                    _logger.LogWarning(
                        "SSLCOMMERZ reported an initiation failure: {Reason}",
                        failedReason);
                }

                if (!status.Equals(
                        "SUCCESS",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return InitiationFailed(
                        "Payment initialization was rejected by SSLCOMMERZ.");
                }

                if (!Uri.TryCreate(
                        gatewayPageUrl,
                        UriKind.Absolute,
                        out Uri? gatewayUri) ||
                    !IsAllowedGatewayUri(gatewayUri))
                {
                    _logger.LogWarning(
                        "SSLCOMMERZ returned an invalid gateway page URL.");

                    return InitiationFailed(
                        "SSLCOMMERZ returned an invalid gateway URL.");
                }

                _logger.LogInformation(
                    "SSLCOMMERZ payment initialization completed for purchase {PurchaseId}.",
                    request.PurchaseId);

                return new SslCommerzPaymentResult
                {
                    Success = true,
                    GatewayPageUrl = gatewayUri.ToString()
                };
            }
            catch (JsonException ex)
            {
                _logger.LogError(
                    ex,
                    "Invalid JSON response received from SSLCOMMERZ.");

                return InitiationFailed(
                    "Invalid response received from SSLCOMMERZ.");
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(
                    ex,
                    "SSLCOMMERZ connection failed. Message: {Message}, InnerException: {InnerException}",
                    ex.Message,
                    ex.InnerException?.Message);

                return InitiationFailed(
                    "Could not connect to SSLCOMMERZ. Please check server connectivity.");
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(
                    ex,
                    "SSLCOMMERZ payment initiation request timed out.");

                return InitiationFailed(
                    "SSLCOMMERZ payment request timed out.");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error during SSLCOMMERZ payment initiation.");

                return InitiationFailed(
                    "An unexpected error occurred during payment initialization.");
            }
        }

        // ==========================================
        // 2. VALIDATE PAYMENT
        // ==========================================

        public async Task<SslCommerzValidationResult>
            ValidatePaymentAsync(string validationId)
        {
            if (string.IsNullOrWhiteSpace(validationId))
            {
                return ValidationFailed(
                    "Validation ID is missing.");
            }

            if (string.IsNullOrWhiteSpace(_settings.StoreId) ||
                string.IsNullOrWhiteSpace(_settings.StorePassword))
            {
                _logger.LogError(
                    "SSLCOMMERZ credentials are not configured for validation.");

                return ValidationFailed(
                    "SSLCOMMERZ credentials are not configured.");
            }

            if (!TryGetGatewayBaseUri(out Uri? baseUri))
            {
                return ValidationFailed(
                    "Invalid SSLCOMMERZ gateway configuration.");
            }

            try
            {
                Uri endpoint = new Uri(
                    baseUri!,
                    "validator/api/validationserverAPI.php");

                // Never log this URL.
                // It contains Store ID and Store Password.

                string requestUrl =
                    endpoint +
                    "?val_id=" +
                    Uri.EscapeDataString(validationId) +
                    "&store_id=" +
                    Uri.EscapeDataString(_settings.StoreId) +
                    "&store_passwd=" +
                    Uri.EscapeDataString(_settings.StorePassword) +
                    "&v=1&format=json";

                using HttpResponseMessage response =
                    await _httpClient.GetAsync(requestUrl);

                string responseBody =
                    await response.Content.ReadAsStringAsync();

                _logger.LogInformation(
                    "SSLCOMMERZ validation HTTP status: {StatusCode}",
                    (int)response.StatusCode);

                if (!response.IsSuccessStatusCode)
                {
                    return ValidationFailed(
                        "Gateway validation request failed. HTTP status: " +
                        (int)response.StatusCode);
                }

                using JsonDocument jsonDocument =
                    JsonDocument.Parse(responseBody);

                JsonElement root = jsonDocument.RootElement;

                if (root.ValueKind != JsonValueKind.Object)
                {
                    return ValidationFailed(
                        "Invalid validation response received from SSLCOMMERZ.");
                }

                string gatewayStatus =
                    ReadString(root, "status");

                string apiConnect =
                    ReadString(root, "APIConnect");

                string transactionId =
                    ReadString(root, "tran_id");

                string returnedValidationId =
                    ReadString(root, "val_id");

                string currency =
                    ReadString(root, "currency");

                if (string.IsNullOrWhiteSpace(currency))
                {
                    currency = ReadString(root, "currency_type");
                }

                string transactionDate =
                    ReadString(root, "tran_date");

                string bankTransactionId =
                    ReadString(root, "bank_tran_id");

                string riskTitle =
                    ReadString(root, "risk_title");

                decimal? amount =
                    ReadDecimal(root, "amount");

                int? riskLevel =
                    ReadInt(root, "risk_level");

                bool successfulGatewayStatus =
                    gatewayStatus.Equals(
                        "VALID",
                        StringComparison.OrdinalIgnoreCase)
                    ||
                    gatewayStatus.Equals(
                        "VALIDATED",
                        StringComparison.OrdinalIgnoreCase);

                bool apiConnected =
                    apiConnect.Equals(
                        "DONE",
                        StringComparison.OrdinalIgnoreCase);

                bool validationIdMatches =
                    returnedValidationId.Equals(
                        validationId,
                        StringComparison.Ordinal);

                bool hasTransactionDetails =
                    !string.IsNullOrWhiteSpace(transactionId) &&
                    amount.HasValue &&
                    !string.IsNullOrWhiteSpace(currency);

                // Risk Level 0 = no risk flagged.
                // Other values require manual review.

                bool isSafeTransaction =
                    riskLevel.HasValue &&
                    riskLevel.Value == 0;

                bool isValid =
                    successfulGatewayStatus &&
                    apiConnected &&
                    validationIdMatches &&
                    hasTransactionDetails &&
                    currency.Equals(
                        "BDT",
                        StringComparison.OrdinalIgnoreCase) &&
                    isSafeTransaction;

                string? errorMessage = null;

                if (!successfulGatewayStatus)
                {
                    errorMessage =
                        "SSLCOMMERZ did not confirm a successful transaction.";
                }
                else if (!apiConnected)
                {
                    errorMessage =
                        "SSLCOMMERZ validation API connection was not confirmed.";
                }
                else if (!validationIdMatches)
                {
                    errorMessage =
                        "Validation ID does not match the gateway response.";
                }
                else if (!hasTransactionDetails)
                {
                    errorMessage =
                        "Required transaction details are missing.";
                }
                else if (!currency.Equals(
                             "BDT",
                             StringComparison.OrdinalIgnoreCase))
                {
                    errorMessage =
                        "Unexpected payment currency. BDT is required.";
                }
                else if (!riskLevel.HasValue)
                {
                    errorMessage =
                        "Payment risk level is missing. Manual verification required.";
                }
                else if (riskLevel.Value != 0)
                {
                    errorMessage =
                        "Payment risk requires manual verification.";
                }

                _logger.LogInformation(
                    "SSLCOMMERZ validation result: Status={GatewayStatus}, APIConnect={APIConnect}, RiskLevel={RiskLevel}, IsValid={IsValid}",
                    gatewayStatus,
                    apiConnect,
                    riskLevel,
                    isValid);

                return new SslCommerzValidationResult
                {
                    IsValid = isValid,

                    GatewayStatus = gatewayStatus,
                    APIConnect = apiConnect,

                    TransactionId = transactionId,
                    ValidationId = returnedValidationId,

                    Amount = amount,
                    Currency = currency,

                    BankTransactionId = bankTransactionId,
                    TransactionDate = transactionDate,

                    RiskLevel = riskLevel,
                    RiskTitle = riskTitle,

                    ErrorMessage = errorMessage
                };
            }
            catch (JsonException ex)
            {
                _logger.LogError(
                    ex,
                    "Invalid JSON response during SSLCOMMERZ payment validation.");

                return ValidationFailed(
                    "Invalid validation response received from SSLCOMMERZ.");
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(
                    ex,
                    "SSLCOMMERZ validation connection failed. Message: {Message}, InnerException: {InnerException}",
                    ex.Message,
                    ex.InnerException?.Message);

                return ValidationFailed(
                    "Could not connect to SSLCOMMERZ Validation API.");
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(
                    ex,
                    "SSLCOMMERZ payment validation request timed out.");

                return ValidationFailed(
                    "SSLCOMMERZ verification request timed out.");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error during SSLCOMMERZ payment validation.");

                return ValidationFailed(
                    "An unexpected error occurred during payment verification.");
            }
        }

        // ==========================================
        // 3. GATEWAY CONFIGURATION HELPERS
        // ==========================================

        private bool TryGetGatewayBaseUri(out Uri? baseUri)
        {
            baseUri = null;

            if (!Uri.TryCreate(
                    _settings.BaseUrl,
                    UriKind.Absolute,
                    out Uri? parsedUri))
            {
                return false;
            }

            if (!IsAllowedGatewayUri(parsedUri))
            {
                return false;
            }

            bool environmentMatchesGateway =
                (string.Equals(
                     _settings.PaymentEnvironment,
                     "Sandbox",
                     StringComparison.Ordinal) &&
                 parsedUri.Host.Equals(
                     "sandbox.sslcommerz.com",
                     StringComparison.OrdinalIgnoreCase)) ||
                (string.Equals(
                     _settings.PaymentEnvironment,
                     "Production",
                     StringComparison.Ordinal) &&
                 parsedUri.Host.Equals(
                     "securepay.sslcommerz.com",
                     StringComparison.OrdinalIgnoreCase));

            if (!environmentMatchesGateway)
            {
                return false;
            }

            baseUri = new Uri(
                parsedUri.GetLeftPart(UriPartial.Authority) + "/");

            return true;
        }

        private static bool IsAllowedGatewayUri(Uri uri)
        {
            if (uri == null ||
                !uri.IsAbsoluteUri ||
                uri.Scheme != Uri.UriSchemeHttps ||
                uri.Port != 443 ||
                !string.IsNullOrEmpty(uri.UserInfo))
            {
                return false;
            }

            return IsAllowedGatewayHost(uri.Host);
        }

        private static bool IsAllowedGatewayHost(string host)
        {
            return host.Equals(
                       "securepay.sslcommerz.com",
                       StringComparison.OrdinalIgnoreCase)
                   ||
                   host.Equals(
                       "sandbox.sslcommerz.com",
                       StringComparison.OrdinalIgnoreCase);
        }

        private bool IsValidHttpsUrl(string? url)
        {
            // Local demo only: Development app talking to the sandbox gateway.
            if (_isDevelopment &&
                Uri.TryCreate(url, UriKind.Absolute, out Uri? local) &&
                local.IsLoopback &&
                local.Scheme == Uri.UriSchemeHttps &&
                string.IsNullOrEmpty(local.UserInfo) &&
                Uri.TryCreate(_settings.BaseUrl, UriKind.Absolute, out Uri? gateway) &&
                gateway.Host.Equals("sandbox.sslcommerz.com", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return Uri.TryCreate(
                       url,
                       UriKind.Absolute,
                       out Uri? uri)
                   &&
                   uri.Scheme == Uri.UriSchemeHttps
                   &&
                   uri.Port == 443
                   &&
                   !uri.IsLoopback
                   &&
                   string.IsNullOrEmpty(uri.UserInfo)
                   &&
                   !uri.Host.Contains(
                       "YOUR-NGROK-URL",
                       StringComparison.OrdinalIgnoreCase);
        }

        // ==========================================
        // 4. JSON HELPER METHODS
        // ==========================================

        private static string ReadString(
            JsonElement root,
            string propertyName)
        {
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty(
                    propertyName,
                    out JsonElement element))
            {
                return string.Empty;
            }

            if (element.ValueKind == JsonValueKind.String)
            {
                return element.GetString() ?? string.Empty;
            }

            if (element.ValueKind == JsonValueKind.Number)
            {
                return element.GetRawText();
            }

            return string.Empty;
        }

        private static decimal? ReadDecimal(
            JsonElement root,
            string propertyName)
        {
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty(
                    propertyName,
                    out JsonElement element))
            {
                return null;
            }

            if (element.ValueKind == JsonValueKind.Number &&
                element.TryGetDecimal(out decimal numericValue))
            {
                return numericValue;
            }

            if (element.ValueKind == JsonValueKind.String &&
                decimal.TryParse(
                    element.GetString(),
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out decimal stringValue))
            {
                return stringValue;
            }

            return null;
        }

        private static int? ReadInt(
            JsonElement root,
            string propertyName)
        {
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty(
                    propertyName,
                    out JsonElement element))
            {
                return null;
            }

            if (element.ValueKind == JsonValueKind.Number &&
                element.TryGetInt32(out int numericValue))
            {
                return numericValue;
            }

            if (element.ValueKind == JsonValueKind.String &&
                int.TryParse(
                    element.GetString(),
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int stringValue))
            {
                return stringValue;
            }

            return null;
        }

        // ==========================================
        // 5. RESULT HELPER METHODS
        // ==========================================

        private static SslCommerzPaymentResult InitiationFailed(
            string message)
        {
            return new SslCommerzPaymentResult
            {
                Success = false,
                GatewayPageUrl = null,
                ErrorMessage = message
            };
        }

        private static SslCommerzValidationResult ValidationFailed(
            string message)
        {
            return new SslCommerzValidationResult
            {
                IsValid = false,
                ErrorMessage = message
            };
        }
    }

    // ==========================================
    // PAYMENT REQUEST MODEL
    // ==========================================

    public class SslCommerzPaymentRequest
    {
        public int PurchaseId { get; set; }

        public decimal Amount { get; set; }

        public string TransactionId { get; set; } =
            string.Empty;

        public string ProductName { get; set; } =
            "Grocery Purchase";

        public string CustomerName { get; set; } =
            string.Empty;

        public string CustomerEmail { get; set; } =
            string.Empty;

        public string CustomerPhone { get; set; } =
            string.Empty;

        public string CustomerAddress { get; set; } =
            "Dhaka";

        public string CustomerCity { get; set; } =
            "Dhaka";
    }

    // ==========================================
    // PAYMENT INITIATION RESULT
    // ==========================================

    public class SslCommerzPaymentResult
    {
        public bool Success { get; set; }

        public string? GatewayPageUrl { get; set; }

        public string? ErrorMessage { get; set; }
    }

    // ==========================================
    // PAYMENT VALIDATION RESULT
    // ==========================================

    public class SslCommerzValidationResult
    {
        public bool IsValid { get; set; }

        public string? GatewayStatus { get; set; }

        public string? APIConnect { get; set; }

        public string? TransactionId { get; set; }

        public string? ValidationId { get; set; }

        public decimal? Amount { get; set; }

        public string? Currency { get; set; }

        public string? BankTransactionId { get; set; }

        public string? TransactionDate { get; set; }

        public int? RiskLevel { get; set; }

        public string? RiskTitle { get; set; }

        public string? ErrorMessage { get; set; }
    }
}
