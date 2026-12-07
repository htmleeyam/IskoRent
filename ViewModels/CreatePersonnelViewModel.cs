
using System.ComponentModel.DataAnnotations;

namespace IskoRent.ViewModels
{
    public class CreatePersonnelViewModel
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(150)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a stall.")]
        [Display(Name = "Assigned Stall")]
        public int? StallId { get; set; }
    }
}
