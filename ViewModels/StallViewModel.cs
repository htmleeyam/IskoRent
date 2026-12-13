
using System.ComponentModel.DataAnnotations;

namespace IskoRent.ViewModels
{
    public class StallViewModel
    {
        public int StallId { get; set; }

        [Required(ErrorMessage = "Stall name is required.")]
        [StringLength(100)]
        [Display(Name = "Stall Name")]
        public string StallName { get; set; } = string.Empty;

        [StringLength(250)]
        [Display(Name = "Location Description")]
        public string? LocationDescription { get; set; }

        [StringLength(20)]
        [Display(Name = "Contact Number")]
        public string? ContactNumber { get; set; }

        [Display(Name = "Active Stall")]
        public bool IsActive { get; set; } = true;
    }
}
