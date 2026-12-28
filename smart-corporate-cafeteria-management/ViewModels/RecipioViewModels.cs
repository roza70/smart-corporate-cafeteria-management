using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.ViewModels
{
    public sealed class RecipioIndexViewModel
    {
        public IReadOnlyList<RecipioConversationSummaryViewModel> Conversations { get; init; }
            = Array.Empty<RecipioConversationSummaryViewModel>();
    }

    public sealed class RecipioConversationSummaryViewModel
    {
        public int Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public string Preview { get; init; } = string.Empty;
        public DateTime UpdatedAtUtc { get; init; }
    }

    public sealed class RecipioSendRequest
    {
        public int? ConversationId { get; set; }

        [Required]
        [StringLength(4000, MinimumLength = 1)]
        public string Message { get; set; } = string.Empty;
    }

    public sealed class RecipioSendResponse
    {
        public int ConversationId { get; init; }
        public string Title { get; init; } = string.Empty;
        public int MessageId { get; init; }
        public string Answer { get; init; } = string.Empty;
        public bool UsedWebGrounding { get; init; }
        public IReadOnlyList<RecipioSourceViewModel> Sources { get; init; }
            = Array.Empty<RecipioSourceViewModel>();
    }

    public sealed class RecipioSourceViewModel
    {
        public string Title { get; init; } = string.Empty;
        public string Url { get; init; } = string.Empty;
    }

    public sealed class RecipioHistoryViewModel
    {
        public int ConversationId { get; init; }
        public string Title { get; init; } = string.Empty;
        public IReadOnlyList<RecipioHistoryMessageViewModel> Messages { get; init; }
            = Array.Empty<RecipioHistoryMessageViewModel>();
    }

    public sealed class RecipioHistoryMessageViewModel
    {
        public int Id { get; init; }
        public string Role { get; init; } = string.Empty;
        public string Content { get; init; } = string.Empty;
        public DateTime CreatedAtUtc { get; init; }
        public bool UsedWebGrounding { get; init; }
        public IReadOnlyList<RecipioSourceViewModel> Sources { get; init; }
            = Array.Empty<RecipioSourceViewModel>();
    }
}
