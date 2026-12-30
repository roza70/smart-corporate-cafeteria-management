using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.Models
{
    public class HygieneChecklist
    {
        public int ChecklistId { get; set; }

        [Required, StringLength(100)]
        public string Area { get; set; } = string.Empty;

        [Required, StringLength(150)]
        public string Activity { get; set; } = string.Empty;

        public int AssignedStaffId { get; set; }
        public CafeteriaStaff? AssignedStaff { get; set; }

        [Required, StringLength(20)]
        public string Frequency { get; set; } = "Daily";

        [StringLength(500)]
        public string? Notes { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public ICollection<HygieneExecution> Executions { get; set; } = new List<HygieneExecution>();
    }
}