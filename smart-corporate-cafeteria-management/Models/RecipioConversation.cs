using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.Models
{
    public class RecipioConversation
    {
        public int RecipioConversationId { get; set; }

        [Required]
        [StringLength(450)]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [StringLength(120)]
        public string Title { get; set; } = "New conversation";

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

        public ApplicationUser? User { get; set; }

        public ICollection<RecipioMessage> Messages { get; set; } = new List<RecipioMessage>();
    }
}
