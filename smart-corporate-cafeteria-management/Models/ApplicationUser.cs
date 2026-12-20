
using Microsoft.AspNetCore.Identity;

namespace smart_corporate_cafeteria_management.Models
{
    public class ApplicationUser : IdentityUser
    {
        // Link to Employee record (for Employee login)
        public int? EmployeeId { get; set; }

        // Link to CafeteriaStaff record
        public int? StaffID { get; set; }

        // Require password change after first login
        public bool MustChangePassword { get; set; } = false;

        // Profile photo path
        public string? ProfilePhotoPath { get; set; }
    }
}
