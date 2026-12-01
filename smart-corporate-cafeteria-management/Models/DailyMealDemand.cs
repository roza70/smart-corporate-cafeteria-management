
using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.Models
{
    public class DailyMealDemand
    {
        public int DemandID { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime DemandDate { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Expected meals must be at least 1.")]
        public int ExpectedMeals { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }
    }
}
