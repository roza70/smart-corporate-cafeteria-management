
using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.Models
{
    public class IngredientPlan
    {
        public int IngredientPlanId { get; set; }

        [Required]
        [StringLength(150)]
        public string PlanName { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Notes { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Required]
        public string CreatedByUserId { get; set; } = string.Empty;

        public ApplicationUser? CreatedByUser { get; set; }

        public ICollection<IngredientPlanItem> Items { get; set; }
            = new List<IngredientPlanItem>();
    }
}
