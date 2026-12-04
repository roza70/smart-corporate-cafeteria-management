
using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.ViewModels
{
    public class IngredientPlanCreateViewModel
    {
        [Required(ErrorMessage = "Please enter a plan name.")]
        [StringLength(150)]
        public string PlanName { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Notes { get; set; }

        public List<IngredientPlanIngredientViewModel> Ingredients
        {
            get; set;
        } = new List<IngredientPlanIngredientViewModel>();
    }

    public class IngredientPlanIngredientViewModel
    {
        public int IngredientId { get; set; }

        public string IngredientName { get; set; } = string.Empty;

        public string Unit { get; set; } = string.Empty;

        public bool IsSelected { get; set; }

        public decimal? Quantity { get; set; }
    }
}
