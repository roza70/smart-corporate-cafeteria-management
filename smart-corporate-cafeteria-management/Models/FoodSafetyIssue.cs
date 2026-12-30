
using System;
using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.Models
{
    public class FoodSafetyIssue
    {
        public int FoodSafetyIssueId { get; set; }

        [Required]
        [StringLength(150)]
        public string IssueTitle { get; set; } = string.Empty;

        [Required]
        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Severity { get; set; } = "Medium";

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Pending";

        public DateTime ReportedAt { get; set; } = DateTime.Now;

        public string? ReportedByUserId { get; set; }

        [StringLength(1000)]
        public string? ResolutionRemarks { get; set; }

        public DateTime? ResolvedAt { get; set; }
    }
}
