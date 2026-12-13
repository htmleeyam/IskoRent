using System.ComponentModel.DataAnnotations;

namespace IskoRent.Models
{
    public class RentalStatusHistory
    {
        [Key]
        public int HistoryId { get; set; }

        // Foreign keys
        public int RentalId { get; set; }

        [Required]
        public string ChangedByUserId { get; set; } = string.Empty;

        // Status information
        [StringLength(50)]
        public string? PreviousStatus { get; set; }

        [Required]
        [StringLength(50)]
        public string NewStatus { get; set; } = string.Empty;

        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

        public string? Notes { get; set; }

        // Navigation properties
        public RentalTransaction RentalTransaction { get; set; }
            = null!;

        public ApplicationUser ChangedByUser { get; set; } = null!;
    }
}