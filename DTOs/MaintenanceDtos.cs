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

        /// <summary>
        /// OK, DUE_SOON, DUE, OVERDUE, NO_DATA or SUSPECT. In <see cref="MyVehicleMaintenanceDto"/> only the three
        /// that need attention arrive; in <see cref="MyVehicleDetailDto"/> (RE-115) every item of the plan.
        /// </summary>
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

    /// <summary>RE-115, Settings › Work › MY VEHICLE: today's vehicle, its whole plan and its service visits.</summary>
    public class MyVehicleDetailDto
    {
        public int? VehicleId { get; set; }
        public string? VehicleName { get; set; }
        public long? Odometer { get; set; }
        public DateTime? OdometerAtUtc { get; set; }
        public string WorstStatus { get; set; } = string.Empty;
        public List<VehicleMaintenanceItemDto> Items { get; set; } = new();
        public List<MyMaintenanceVisitDto> Visits { get; set; } = new();
        public DateTime? HistorySince { get; set; }
        public bool HasOlder { get; set; }
    }

    /// <summary>One visit to the shop: the items done the same day at the same odometer.</summary>
    public class MyMaintenanceVisitDto
    {
        public DateTime PerformedOn { get; set; }
        public long Odometer { get; set; }
        public bool IsBaseline { get; set; }
        public bool IsEstimated { get; set; }
        public List<string> Items { get; set; } = new();
    }
}
