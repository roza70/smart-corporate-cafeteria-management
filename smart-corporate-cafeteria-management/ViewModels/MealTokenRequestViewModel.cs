
using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.ViewModels
{
    public class MealTokenRequestViewModel
    {
        [Required(ErrorMessage = "Employee ID is required.")]
        [Range(1, int.MaxValue, ErrorMessage = "Enter a valid Employee ID.")]
        public int EmployeeID { get; set; }

        [Required(ErrorMessage = "Employee name is required.")]
        [StringLength(150)]
        public string EmployeeName { get; set; } = string.Empty;
    }
}
