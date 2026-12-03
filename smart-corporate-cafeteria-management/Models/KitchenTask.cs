
using System;
using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.Models
{
    public class KitchenTask
    {
        public int TaskID { get; set; }

        // Task Information
        [Required(ErrorMessage = "Task title is required.")]
        [StringLength(150)]
        public string TaskTitle { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime TaskDate { get; set; }

        // Assigned Staff Information
        [Required]
        public int AssignedToStaffID { get; set; }

        public CafeteriaStaff? AssignedToStaff { get; set; }

        // Task Status and Priority
        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Pending";

        [Required]
        [StringLength(20)]
        public string Priority { get; set; } = "Medium";

        // Task Creator Information
        public string CreatedByUserId { get; set; } = string.Empty;

        public ApplicationUser? CreatedByUser { get; set; }

        // Timestamps
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }
    }
}
