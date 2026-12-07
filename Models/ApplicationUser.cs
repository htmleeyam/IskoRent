
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace IskoRent.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(150)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(30)]
        public string? StudentNumber { get; set; }

        public int? StallId { get; set; }

        public bool IsActive { get; set; } = true;

        public bool MustChangePassword { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Stall? Stall { get; set; }
    }
}
