using IskoRent.Helpers;
using IskoRent.Models;

namespace IskoRent.ViewModels
{
    public class EquipmentManagementViewModel
    {
        public string? SearchTerm { get; set; }
        public int? CategoryId { get; set; }
        public int? StallId { get; set; }
        public bool ShowInactive { get; set; }

        public bool IsAdmin { get; set; }
        public string? AssignedStallName { get; set; }
        public bool HasAssignedStall { get; set; }

        public List<EquipmentListItemViewModel> Items { get; set; } = new();
        public List<EquipmentCategory> Categories { get; set; } = new();
        public List<Stall> Stalls { get; set; } = new();
    }

    public class EquipmentListItemViewModel
    {
        public int EquipmentId { get; set; }
        public string EquipmentName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string StallName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public int TotalQuantity { get; set; }
        public int AvailableQuantity { get; set; }
        public string ConditionStatus { get; set; } = "Good";
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public string AvailabilityLabel =>
            EquipmentAvailabilityHelper.GetAvailabilityStatus(
                AvailableQuantity,
                ConditionStatus);

        public string AvailabilityBadgeClass =>
            EquipmentAvailabilityHelper.GetAvailabilityBadgeClass(
                AvailableQuantity,
                ConditionStatus);
    }
}
