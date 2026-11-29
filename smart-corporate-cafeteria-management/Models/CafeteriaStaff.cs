
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.Models
{
    public class CafeteriaStaff
    {
        public int StaffID { get; set; }

        public string StaffName { get; set; } = string.Empty;

        public string NIDNumber { get; set; } = string.Empty;

        public string Gender { get; set; } = string.Empty;

        public DateTime DateOfBirth { get; set; }

        [Required(ErrorMessage = "Phone number is required.")]
        [RegularExpression(
            @"^01[3-9]\d{8}$",
            ErrorMessage = "Enter a valid 11-digit Bangladesh mobile number (e.g. 01712345678).")]
        public string PhoneNumber { get; set; } = string.Empty;

        public string? Address { get; set; }

        public DateTime JoiningDate { get; set; }

        public decimal? Salary { get; set; }

        public bool Status { get; set; } = true;

        // One staff member can have multiple role assignments
        public ICollection<StaffRoleAssignment> StaffRoleAssignments
        {
            get;
            set;
        } = new List<StaffRoleAssignment>();
    }
}
