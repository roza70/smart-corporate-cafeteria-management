
using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.Models
{
    public class Employee
    {
        public int EmployeeId { get; set; }

        public string EmployeeName { get; set; } = string.Empty;

        public string? Email { get; set; }

        [Required(ErrorMessage = "Phone number is required.")]
        [RegularExpression(
            @"^01[3-9]\d{8}$",
            ErrorMessage = "Please enter a valid 11-digit Bangladesh mobile number (e.g. 01712345678).")]
        public string Phone { get; set; } = string.Empty;

        public int DepartmentId { get; set; }

        public Department? Department { get; set; }
    }
}
