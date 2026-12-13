using System.ComponentModel.DataAnnotations;

namespace IskoRent.ViewModels
{
    public class RentalRequestViewModel
    {
        public int EquipmentId { get; set; }

        // Display-only context populated from the database
        public string EquipmentName { get; set; } = string.Empty;
        public string? EquipmentDescription { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string StallName { get; set; } = string.Empty;
        public string? StallLocation { get; set; }
        public int TotalQuantity { get; set; }
        public int AvailableQuantity { get; set; }
        public string ConditionStatus { get; set; } = "Good";

        [Required(ErrorMessage = "Quantity is required.")]
        [Range(1, 10000, ErrorMessage = "Quantity must be at least 1.")]
        [Display(Name = "Quantity to Borrow")]
        public int Quantity { get; set; } = 1;

        [Required(ErrorMessage = "Expected return date and time is required.")]
        [Display(Name = "Expected Return Date & Time")]
        [DataType(DataType.DateTime)]
        public DateTime ExpectedReturnDate { get; set; }

        [Required(ErrorMessage = "Purpose of rental is required.")]
        [StringLength(500, ErrorMessage = "Purpose cannot exceed 500 characters.")]
        [Display(Name = "Purpose")]
        public string Purpose { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Remarks cannot exceed 500 characters.")]
        [Display(Name = "Additional Remarks (Optional)")]
        public string? Remarks { get; set; }
    }
}
