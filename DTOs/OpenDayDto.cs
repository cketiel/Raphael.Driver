namespace Raphael.Driver.DTOs
{
    /// <summary>RE-121: copy of Raphael.Shared.DTOs.OpenDayDto.</summary>
    public class OpenDayDto
    {
        public int PullInScheduleId { get; set; }
        public int VehicleRouteId { get; set; }
        public string? RouteName { get; set; }
        public DateTime Day { get; set; }
        public bool ClosedBySystem { get; set; }
        public TimeSpan? ClosedAt { get; set; }
    }

    /// <summary>RE-121: copy of Raphael.Shared.DTOs.LateCloseDto and its reason codes.</summary>
    public class LateCloseDto
    {
        public string Reason { get; set; } = LateCloseReasons.Forgot;
    }

    public static class LateCloseReasons
    {
        public const string Forgot = "FORGOT";
        public const string AppProblem = "APP_PROBLEM";
        public const string TripLeftOpen = "TRIP_LEFT_OPEN";
        public const string NoSignal = "NO_SIGNAL";
        public const string Other = "OTHER";

        /// <summary>What the driver reads, and the code it sends.</summary>
        public static readonly IReadOnlyList<(string Text, string Code)> Choices = new[]
        {
            ("I forgot to press Pull-in", Forgot),
            ("A trip was left open and Pull-in did not show", TripLeftOpen),
            ("The app did not let me", AppProblem),
            ("I had no signal", NoSignal),
            ("Something else", Other)
        };
    }
}
