using System.ComponentModel.DataAnnotations;
using smart_corporate_cafeteria_management.Models;

namespace smart_corporate_cafeteria_management.ViewModels
{
    public class ChecklistFormViewModel
    {
        public static readonly string[] Areas =
        {
            "Food Preparation Area", "Cooking Area", "Kitchen Floor", "Food Storage Area",
            "Refrigerator", "Utensils and Equipment", "Handwashing Station", "Waste Disposal Area"
        };

        public static readonly string[] Frequencies = { "Daily", "Weekly" };

        public int ChecklistId { get; set; }

        [Required(ErrorMessage = "Choose a cleaning area.")]
        public string Area { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter the cleaning activity."), StringLength(150)]
        public string Activity { get; set; } = string.Empty;

        [Required(ErrorMessage = "Select a staff member.")]
        public int? AssignedStaffId { get; set; }

        [Required]
        public string Frequency { get; set; } = "Daily";

        [StringLength(500)]
        public string? Notes { get; set; }

        public bool IsActive { get; set; } = true;
    }

    public class ExecutionInputModel
    {
        public int ChecklistId { get; set; }

        [Required, RegularExpression("Completed|Failed", ErrorMessage = "Choose Completed or Failed.")]
        public string Status { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Remarks { get; set; }
    }

    public record ChecklistRow(HygieneChecklist Checklist, HygieneExecution? Current, bool CanRecord)
    {
        public string Status => Current?.Status ?? "Pending";
    }
}