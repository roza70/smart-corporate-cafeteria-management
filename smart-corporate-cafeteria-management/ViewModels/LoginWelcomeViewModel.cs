namespace smart_corporate_cafeteria_management.ViewModels
{
    public sealed class LoginWelcomeViewModel
    {
        public string DisplayName { get; init; } = string.Empty;
        public string Role { get; init; } = string.Empty;
        public string Greeting { get; init; } = string.Empty;
        public string Nonce { get; init; } = string.Empty;
    }
}
