
using System.ComponentModel.DataAnnotations;

namespace IskoRent.Models
{
    public class RentalTransaction
    {
        [Key]
        public int RentalId { get; set; }

        // Foreign keys
        [Required]
        public string BorrowerId { get; set; } = string.Empty;

        public int StallId { get; set; }

        public string? ProcessedByUserId { get; set; }

        public string? ReleasedByUserId { get; set; }

        public string? ReceivedByUserId { get; set; }

        // Rental information
        public DateTime RequestDate { get; set; } = DateTime.UtcNow;

        public DateTime ExpectedReturnDate { get; set; }

        public DateTime? ApprovedAt { get; set; }

        public DateTime? ReleasedAt { get; set; }

        public DateTime? ReturnedAt { get; set; }

        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "Pending";

        [Required]
        public string Purpose { get; set; } = string.Empty;

        public string? Remarks { get; set; }

        public string? RejectionReason { get; set; }

        // Navigation properties
        public ApplicationUser Borrower { get; set; } = null!;

        public Stall Stall { get; set; } = null!;

        public ApplicationUser? ProcessedByUser { get; set; }

        public ApplicationUser? ReleasedByUser { get; set; }

        public ApplicationUser? ReceivedByUser { get; set; }

        public ICollection<RentalDetail> RentalDetails { get; set; }
            = new List<RentalDetail>();

        public ICollection<RentalStatusHistory> StatusHistory { get; set; }
            = new List<RentalStatusHistory>();
    }
}