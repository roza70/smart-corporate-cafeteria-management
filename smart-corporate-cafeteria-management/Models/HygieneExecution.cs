using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.Models
{
    public class HygieneExecution
    {
        public int ExecutionId { get; set; }
        public DbSet<TemperatureReading> TemperatureReadings { get; set; }

        public int ChecklistId { get; set; }
        public HygieneChecklist? Checklist { get; set; }

        public DateTime ExecutionDate { get; set; }

        [Required, StringLength(20)]
        public string Status { get; set; } = "Completed";

        [StringLength(500)]
        public string? Remarks { get; set; }

        [Required]
        public string RecordedByUserId { get; set; } = string.Empty;
        public ApplicationUser? RecordedByUser { get; set; }

        public DateTime RecordedAt { get; set; }
    }
}