
using System.ComponentModel.DataAnnotations;

namespace IskoRent.Models
{
    public class RentalDetail
    {
        [Key]
        public int RentalDetailId { get; set; }

        // Foreign keys
        public int RentalId { get; set; }

        public int EquipmentId { get; set; }

        public int Quantity { get; set; }

        public string? ConditionAtRelease { get; set; }

        public string? ConditionAtReturn { get; set; }

        public string? Remarks { get; set; }

        // Navigation properties
        public RentalTransaction RentalTransaction { get; set; }
            = null!;

        public Equipment Equipment { get; set; } = null!;
    }
}