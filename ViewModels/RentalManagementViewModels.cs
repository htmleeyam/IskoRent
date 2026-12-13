namespace IskoRent.ViewModels
{
    public class RentalManagementViewModel
    {
        public string? StatusFilter { get; set; }
        public List<RentalManagementItemViewModel> Rentals { get; set; } = new();
    }

    public class RentalManagementItemViewModel
    {
        public int RentalId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string? StudentNumber { get; set; }
        public string? StudentEmail { get; set; }
        public string StallName { get; set; } = string.Empty;
        public string EquipmentName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public string Purpose { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime RequestDate { get; set; }
        public DateTime ExpectedReturnDate { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public DateTime? ReleasedAt { get; set; }
        public DateTime? ReturnedAt { get; set; }
        public string? Remarks { get; set; }
        public string? RejectionReason { get; set; }
    }

    public class StudentRentalHistoryViewModel
    {
        public List<StudentRentalHistoryItemViewModel> Rentals { get; set; } = new();
    }

    public class StudentRentalHistoryItemViewModel
    {
        public int RentalId { get; set; }
        public string EquipmentName { get; set; } = string.Empty;
        public string StallName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime RequestDate { get; set; }
        public DateTime ExpectedReturnDate { get; set; }
        public DateTime? ReleasedAt { get; set; }
        public DateTime? ReturnedAt { get; set; }
        public string? RejectionReason { get; set; }
    }
}
