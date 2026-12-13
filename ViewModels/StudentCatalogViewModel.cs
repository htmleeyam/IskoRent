using IskoRent.Helpers;
using IskoRent.Models;

namespace IskoRent.ViewModels
{
    public class StudentCatalogViewModel
    {
        public string? SearchTerm { get; set; }
        public int? CategoryId { get; set; }
        public int? StallId { get; set; }
        public bool AvailableOnly { get; set; }

        public List<CatalogEquipmentItemViewModel> Equipment { get; set; } = new();
        public List<EquipmentCategory> Categories { get; set; } = new();
        public List<Stall> Stalls { get; set; } = new();
    }

    public class CatalogEquipmentItemViewModel
    {
        public int EquipmentId { get; set; }
        public string EquipmentName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string StallName { get; set; } = string.Empty;
        public string? StallLocation { get; set; }
        public int TotalQuantity { get; set; }
        public int AvailableQuantity { get; set; }
        public string ConditionStatus { get; set; } = "Good";

        public string AvailabilityLabel =>
            EquipmentAvailabilityHelper.GetAvailabilityStatus(
                AvailableQuantity,
                ConditionStatus);

        public string AvailabilityBadgeClass =>
            EquipmentAvailabilityHelper.GetAvailabilityBadgeClass(
                AvailableQuantity,
                ConditionStatus);

        public bool CanRequest =>
            EquipmentAvailabilityHelper.IsAvailableForRental(
                AvailableQuantity,
                ConditionStatus);
    }
}
