
using System.ComponentModel.DataAnnotations;

namespace IskoRent.Models
{
    public class Stall
    {
        [Key]
        public int StallId { get; set; }

        [Required]
        [StringLength(100)]
        public string StallName { get; set; } = string.Empty;

        public string? LocationDescription { get; set; }

        [StringLength(20)]
        public string? ContactNumber { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation properties
        public ICollection<ApplicationUser> Personnel { get; set; }
            = new List<ApplicationUser>();

        public ICollection<Equipment> Equipment { get; set; }
            = new List<Equipment>();

        public ICollection<RentalTransaction> RentalTransactions { get; set; }
            = new List<RentalTransaction>();
    }
}