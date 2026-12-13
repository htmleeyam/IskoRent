namespace IskoRent.Helpers
{
    public static class EquipmentAvailabilityHelper
    {
        public static readonly IReadOnlyList<string> ConditionStatuses =
        [
            "Good",
            "Fair",
            "Under Maintenance"
        ];

        public static string GetAvailabilityStatus(
            int availableQuantity,
            string? conditionStatus)
        {
            if (string.Equals(
                conditionStatus?.Trim(),
                "Under Maintenance",
                StringComparison.OrdinalIgnoreCase))
            {
                return "Under Maintenance";
            }

            return availableQuantity > 0 ? "Available" : "Rented";
        }

        public static string GetAvailabilityBadgeClass(
            int availableQuantity,
            string? conditionStatus)
        {
            return GetAvailabilityStatus(availableQuantity, conditionStatus) switch
            {
                "Available" => "bg-success",
                "Rented" => "bg-primary",
                "Under Maintenance" => "bg-warning text-dark",
                _ => "bg-secondary"
            };
        }

        public static bool IsAvailableForRental(
            int availableQuantity,
            string? conditionStatus,
            bool isActive = true)
        {
            return isActive
                && availableQuantity > 0
                && !string.Equals(
                    conditionStatus?.Trim(),
                    "Under Maintenance",
                    StringComparison.OrdinalIgnoreCase);
        }
    }
}
