namespace Raphael.Driver.DTOs
{
    // Copies of Raphael.Backend/Raphael.Shared/DTOs/Maintenance/MaintenanceDtos.cs (RE-112).
    // ⚠️ Manual copies: a field added there and not here is a field this app never sees.

    /// <summary>One maintenance item of a vehicle and how far it is.</summary>
    public class VehicleMaintenanceItemDto
    {
        public int MaintenanceItemId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int IntervalMiles { get; set; }

        /// <summary>DUE_SOON, DUE or OVERDUE here: the server sends only what needs attention.</summary>
        public string Status { get; set; } = string.Empty;

        public long? LastServiceOdometer { get; set; }
        public DateTime? LastServiceOn { get; set; }
        public bool LastServiceEstimated { get; set; }
        public long? NextDueOdometer { get; set; }

        /// <summary>Miles to the next service; negative when past it.</summary>
        public long? MilesLeft { get; set; }
        public int? EstimatedDaysLeft { get; set; }
    }

    /// <summary>The vehicle of the driver's line today and its items that need attention. Read only.</summary>
    public class MyVehicleMaintenanceDto
    {
        public int? VehicleId { get; set; }
        public string? VehicleName { get; set; }
        public long? Odometer { get; set; }
        public List<VehicleMaintenanceItemDto> Items { get; set; } = new();
    }
}
