using System.Globalization;
using Raphael.Driver.DTOs;

namespace Raphael.Driver.Helpers
{
    /// <summary>
    /// RE-115: how pay figures read on screen. English for now (BACKLOG §43: bilingual later).
    /// Every figure shown is one the amount is made of, so the screen never contradicts itself.
    /// </summary>
    public static class EarningsText
    {
        private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");

        public static string Money(decimal value) => value.ToString("C2", Us);

        public static string Duration(int minutes) => minutes < 60
            ? $"{minutes} min"
            : minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60} h {minutes % 60} min";

        /// <summary>Miles are measured to the tenth (the server keeps them so): shown exactly, never rounded further.</summary>
        public static string Miles(double miles) => $"{Math.Round(miles, 1).ToString("0.0", Us)} mi";

        public static string Rate(DriverPayRateType type, decimal rate) =>
            type == DriverPayRateType.Hourly ? $"{Money(rate)} / hour" : $"{Money(rate)} / mile";

        public static string RateKind(DriverPayRateType type) => type == DriverPayRateType.Hourly ? "Paid by the hour" : "Paid by the mile";

        public static string Date(DateTime date) => date.ToString("ddd, MMM d", Us);

        public static string LongDate(DateTime date) => date.ToString("MMM d, yyyy", Us);

        /// <summary>"6 h 25 min × $18.00 / hour": the two numbers whose product is the amount.</summary>
        public static string Formula(DriverEarningsDayDto day)
        {
            if (day.RateType is not DriverPayRateType type || day.Rate is not decimal rate) return string.Empty;
            return type == DriverPayRateType.Hourly
                ? $"{Duration(day.PaidMinutes)} × {Rate(type, rate)}"
                : $"{Miles(day.PassengerMiles ?? 0)} with patients × {Rate(type, rate)}";
        }

        /// <summary>What a day without an amount means, in one sentence. Empty when it has one.</summary>
        public static string Explain(DriverEarningsDayDto day) => day.State switch
        {
            DriverEarningsDayState.NotStarted => "Your workday has not started yet. Your hours will show here once you do the Pull-out.",
            DriverEarningsDayState.Calculating => "Your route is closed. We are working out your day: it will be ready in a few minutes.",
            DriverEarningsDayState.Unavailable => "Today's figures can't be worked out yet. They will be available after the automatic calculation, once your route is closed.",
            _ when day.Amount is null => "There is no pay rate on file for this day. Please ask the office.",
            DriverEarningsDayState.Provisional => "Provisional: counted up to now. It becomes final when you close your route (Pull-in).",
            _ => string.Empty
        };
    }
}
