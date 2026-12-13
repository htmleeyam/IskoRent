using System.ComponentModel.DataAnnotations;

namespace IskoRent.ViewModels
{
    public class EquipmentViewModel
    {
        public int EquipmentId { get; set; }

        [Required(ErrorMessage = "Please select a stall.")]
        [Display(Name = "Stall")]
        public int StallId { get; set; }

        [Required(ErrorMessage = "Please select a category.")]
        [Display(Name = "Category")]
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Equipment name is required.")]
        [StringLength(150, ErrorMessage = "Equipment name cannot exceed 150 characters.")]
        [Display(Name = "Equipment Name")]
        public string EquipmentName { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters.")]
        [Display(Name = "Description")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Total quantity is required.")]
        [Range(1, 10000, ErrorMessage = "Total quantity must be between 1 and 10,000.")]
        [Display(Name = "Total Quantity")]
        public int TotalQuantity { get; set; } = 1;

        [Required(ErrorMessage = "Available quantity is required.")]
        [Range(0, 10000, ErrorMessage = "Available quantity must be between 0 and 10,000.")]
        [Display(Name = "Available Quantity")]
        public int AvailableQuantity { get; set; } = 1;

        [Required(ErrorMessage = "Condition status is required.")]
        [StringLength(50)]
        [Display(Name = "Condition Status")]
        public string ConditionStatus { get; set; } = "Good";

        [Display(Name = "Active Equipment")]
        public bool IsActive { get; set; } = true;

        // Read-only context for StallPersonnel views
        public bool IsStallLocked { get; set; }
        public string? LockedStallName { get; set; }
    }
}
