using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace smart_corporate_cafeteria_management.Models
{
    public class TemperatureReading
    {
        public int Id { get; set; }

        [Required, StringLength(80), Display(Name = "Storage unit")]
        public string StorageUnit { get; set; } = "";

        [Required, StringLength(30), Display(Name = "Storage type")]
        public string StorageType { get; set; } = "";

        [Range(-50, 150), Column(TypeName = "decimal(5,2)"), Display(Name = "Temperature (°C)")]
        public decimal Temperature { get; set; }

        [Range(-50, 150), Column(TypeName = "decimal(5,2)"), Display(Name = "Minimum (°C)")]
        public decimal Minimum { get; set; }

        [Range(-50, 150), Column(TypeName = "decimal(5,2)"), Display(Name = "Maximum (°C)")]
        public decimal Maximum { get; set; }

        [Display(Name = "Recorded at")]
        public DateTime RecordedAt { get; set; } = DateTime.Now;

        [StringLength(500)]
        public string? Remarks { get; set; }

        // Calculated, not stored in the database.
        [NotMapped]
        public bool IsViolation => Temperature < Minimum || Temperature > Maximum;
    }
}