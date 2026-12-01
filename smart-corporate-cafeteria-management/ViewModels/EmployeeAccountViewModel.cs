
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace smart_corporate_cafeteria_management.ViewModels
{
    public class EmployeeAccountViewModel
    {
        [Required(ErrorMessage = "Please select an employee.")]
        [Display(Name = "Employee")]
        public int EmployeeId { get; set; }

        [Required(ErrorMessage = "Temporary password is required.")]
        [StringLength(100, MinimumLength = 8,
            ErrorMessage = "Password must be at least 8 characters.")]
        [DataType(DataType.Password)]
        [Display(Name = "Temporary Password")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please confirm the temporary password.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm Temporary Password")]
        [Compare("Password",
            ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        public List<SelectListItem> AvailableEmployees { get; set; }
            = new List<SelectListItem>();
    }
}
