using Raphael.Driver.DTOs;
using Raphael.Driver.Services;

namespace Raphael.Driver.Helpers
{
    /// <summary>
    /// RE-121: an earlier day left without Pull-in. Before the next Pull-out the driver says why; it takes
    /// one tap and the answer goes through the outbox, so no signal never stops the route.
    /// </summary>
    /// <remarks>
    /// The odometer and the inspection of that day are not asked again: this morning's reading would carry
    /// the night's private miles, and an inspection done now would describe this morning's vehicle.
    /// </remarks>
    public static class OpenDayPrompt
    {
        /// <summary>True when there was an open day and the driver answered.</summary>
        public static async Task<bool> AskAsync(IScheduleService schedules, string? runLogin)
        {
            if (string.IsNullOrWhiteSpace(runLogin)) return false;
            var open = await schedules.GetOpenDayAsync(runLogin);
            if (open is null) return false;
            return await AskAsync(schedules, open);
        }

        public static async Task<bool> AskAsync(IScheduleService schedules, OpenDayDto open)
        {
            var day = open.Day.ToString("dddd, MMM d", System.Globalization.CultureInfo.InvariantCulture);
            var title = open.ClosedBySystem && open.ClosedAt is TimeSpan at
                ? $"{day}: Pull-in was not pressed. The system closed the day at {DateTime.MinValue.Add(at):h:mm tt}, with no odometer. Why was it left open?"
                : $"{day}: Pull-in was not pressed. Why was it left open?";
            var texts = LateCloseReasons.Choices.Select(c => c.Text).ToArray();

            // An answer is needed: dismissing the sheet asks again.
            string? picked = null;
            while (picked is null || !texts.Contains(picked))
                picked = await Shell.Current.DisplayActionSheet(title, null, null, texts);

            var code = LateCloseReasons.Choices.First(c => c.Text == picked).Code;
            await schedules.LateCloseAsync(open.PullInScheduleId, code);
            await Shell.Current.DisplayAlert("Thank you",
                "The office will see your answer. Press Pull-in at the end of every day: it closes your day and stops sharing your location.", "OK");
            return true;
        }
    }
}
