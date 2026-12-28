using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.Models
{
    public class RecipioMessage
    {
        public int RecipioMessageId { get; set; }

        [Required]
        public int RecipioConversationId { get; set; }

        [Required]
        [StringLength(20)]
        public string Role { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty;

        public bool UsedWebGrounding { get; set; }

        public string? SourcesJson { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public RecipioConversation? Conversation { get; set; }
    }
}
