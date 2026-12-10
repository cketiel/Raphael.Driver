namespace Raphael.Driver.DTOs
{
    // Copies of Raphael.Backend/Raphael.Shared/DTOs/DriverEarningsDtos.cs and of the enum in
    // Raphael.Shared/Entities/DriverPayRate.cs (RE-115).
    // ⚠️ Manual copies: a field added there and not here is a field this app never sees.

    /// <summary>Sent as a number (0 hourly, 1 per mile).</summary>
    public enum DriverPayRateType
    {
        Hourly = 0,
        PerMile = 1
    }

    public class DriverEarningsDto
    {
        public DriverPayRateInfoDto? CurrentRate { get; set; }
        public DateTime Today { get; set; }
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public List<DriverEarningsDayDto> Days { get; set; } = new();
        public decimal TotalAmount { get; set; }
        public int TotalPaidMinutes { get; set; }
        public double TotalPassengerMiles { get; set; }
        public int TotalTrips { get; set; }
        public int ProvisionalDays { get; set; }
        public int DaysWithoutAmount { get; set; }
    }

    public class DriverPayRateInfoDto
    {
        public DriverPayRateType RateType { get; set; }
        public decimal Rate { get; set; }
        public DateTime EffectiveFrom { get; set; }
    }

    public static class DriverEarningsDayState
    {
        public const string Final = "Final";
        public const string Provisional = "Provisional";
        public const string Calculating = "Calculating";
        public const string NotStarted = "NotStarted";
        public const string Unavailable = "Unavailable";
    }

    public class DriverEarningsDayDto
    {
        public DateTime Date { get; set; }
        public string State { get; set; } = DriverEarningsDayState.Final;
        public DriverPayRateType? RateType { get; set; }
        public decimal? Rate { get; set; }
        public int PaidMinutes { get; set; }
        public double? PassengerMiles { get; set; }
        public int TripsCompleted { get; set; }
        public int WithPatientMinutes { get; set; }
        public int InspectionMinutes { get; set; }
        public int WaitingMinutes { get; set; }
        public int DrivingMinutes { get; set; }
        public int OtherMinutes { get; set; }
        public decimal? PayUnits { get; set; }
        public decimal? Amount { get; set; }
    }
}
