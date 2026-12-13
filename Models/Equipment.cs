
using System.ComponentModel.DataAnnotations;

namespace IskoRent.Models
{
    public class Equipment
    {
        [Key]
        public int EquipmentId { get; set; }

        // Foreign keys
        public int StallId { get; set; }
        public int CategoryId { get; set; }

        [Required]
        [StringLength(150)]
        public string EquipmentName { get; set; } = string.Empty;

        public string? Description { get; set; }

        public int TotalQuantity { get; set; }

        public int AvailableQuantity { get; set; }

        [StringLength(50)]
        public string? ConditionStatus { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation properties
        public Stall Stall { get; set; } = null!;

        public EquipmentCategory Category { get; set; } = null!;

        public ICollection<RentalDetail> RentalDetails { get; set; }
            = new List<RentalDetail>();
    }
}