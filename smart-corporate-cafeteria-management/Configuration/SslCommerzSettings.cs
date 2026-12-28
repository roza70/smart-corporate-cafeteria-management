
namespace smart_corporate_cafeteria_management.Configuration
{
    public class SslCommerzSettings
    {
        public string StoreId { get; set; } = string.Empty;

        public string StorePassword { get; set; } = string.Empty;

        public string BaseUrl { get; set; } =
            "https://sandbox.sslcommerz.com";

        public string PaymentEnvironment { get; set; } = "Production";

        public string SuccessUrl { get; set; } = string.Empty;

        public string FailUrl { get; set; } = string.Empty;

        public string CancelUrl { get; set; } = string.Empty;

        // Public HTTPS endpoint for SSLCOMMERZ IPN notifications
        public string IpnUrl { get; set; } = string.Empty;

        public string IpAddress { get; set; } = "127.0.0.1";
    }
}
