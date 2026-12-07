
namespace IskoRent.ViewModels
{
    public class UserManagementViewModel
    {
        public string? SearchTerm { get; set; }

        public List<UserListItemViewModel> Users { get; set; }
            = new List<UserListItemViewModel>();
    }

    public class UserListItemViewModel
    {
        public string UserId { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Role { get; set; } = string.Empty;

        public string? StallName { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
