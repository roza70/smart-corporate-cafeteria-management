using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.Models
{
    public class FoodInspection
    {
        public int Id { get; set; }
        [Required, StringLength(100)] public string Area { get; set; } = "";
        [Required, StringLength(100)] public string Inspector { get; set; } = "";
        public DateTime InspectedAt { get; set; } = DateTime.Now;
        [Required, RegularExpression("Passed|Failed")] public string Result { get; set; } = "Passed";
        [StringLength(500)] public string? Remarks { get; set; }
    }

    public class SafetyIssue
    {
        public int Id { get; set; }
        [Required, StringLength(150)] public string Title { get; set; } = "";
        [Required, RegularExpression("Low|Medium|Critical")] public string Severity { get; set; } = "Low";
        [Required, RegularExpression("Open|Resolved")] public string Status { get; set; } = "Open";
        [StringLength(500)] public string? CorrectiveAction { get; set; }
        public DateTime ReportedAt { get; set; } = DateTime.Now;
    }
}