
using System;
using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.Models
{
    public class EmployeeFeedback
    {
        [Key]
        public int FeedbackId { get; set; }

        // Optional: Employee feedback can be linked to a meal collection.
        // Staff feedback does not require a meal collection.
        public int? CollectionID { get; set; }

        public MealCollection? MealCollection { get; set; }

        // Identifies the user who submitted the feedback.
        // Nullable to keep existing feedback records compatible.
        public string? UserId { get; set; }

        public ApplicationUser? User { get; set; }

        // Date of the lunch being reviewed.
        public DateTime? MealDate { get; set; }

        [Required(ErrorMessage = "Please provide a rating.")]
        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5.")]
        public int Rating { get; set; }

        [StringLength(1000, ErrorMessage = "Comments cannot exceed 1000 characters.")]
        public string? Comments { get; set; }

        public DateTime SubmittedAt { get; set; } = DateTime.Now;
    }
}
