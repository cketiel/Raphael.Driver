using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Raphael.Driver.DTOs;
using Raphael.Driver.Helpers;
using Raphael.Driver.Services;

namespace Raphael.Driver.ViewModels
{
    /// <summary>One day on the earnings screen, with its text ready.</summary>
    public sealed partial class EarningsDayItem : ObservableObject
    {
        private static readonly System.Globalization.CultureInfo Us = System.Globalization.CultureInfo.GetCultureInfo("en-US");

        public EarningsDayItem(DriverEarningsDayDto day, bool isToday)
        {
            Day = day;
            IsToday = isToday;
            DayNumber = day.Date.Day.ToString(Us);
            Weekday = isToday ? "TODAY" : day.Date.ToString("ddd", Us).ToUpperInvariant();
            Month = day.Date.ToString("MMM", Us).ToUpperInvariant();
            DateText = isToday ? $"Today · {EarningsText.Date(day.Date)}" : EarningsText.Date(day.Date);
            AmountText = day.Amount is decimal a ? EarningsText.Money(a) : "—";
            Formula = EarningsText.Formula(day);
            Note = EarningsText.Explain(day);
            IsProvisional = day.State == DriverEarningsDayState.Provisional;
            HasFigures = day.State is DriverEarningsDayState.Final or DriverEarningsDayState.Provisional;
            HasAmount = day.Amount is not null;
            IsPerMile = day.RateType == DriverPayRateType.PerMile;
            IsHourly = !IsPerMile;
            HasRate = day.RateType is not null && day.Rate is not null;
            RateGlyph = IsPerMile ? "" : "";                       // road / clock
            RateChip = HasRate ? (IsPerMile ? $"{EarningsText.Money(day.Rate!.Value)} / mile" : $"{EarningsText.Money(day.Rate!.Value)} / hour") : "No rate";
            PaidTimeText = EarningsText.Duration(day.PaidMinutes);
            MilesText = day.PassengerMiles is double m ? EarningsText.Miles(m) : "—";
            TripsText = day.TripsCompleted.ToString(Us);
            SummaryText = !HasFigures ? string.Empty
                : IsPerMile ? $"{MilesText} with patients · {Trips(day.TripsCompleted)}"
                : $"{PaidTimeText} paid · {Trips(day.TripsCompleted)}";

            Parts = new List<EarningsPart>
            {
                new("With patients", day.WithPatientMinutes, "OkColor"),
                new("Driving to pick up", day.DrivingMinutes, "AccentColor"),
                new("Waiting", day.WaitingMinutes, "WarnColor"),
                new("Vehicle inspection", day.InspectionMinutes, "BrandTealColor"),
                new("Other paid time", day.OtherMinutes, "BorderColor"),
            }.Where(p => p.Minutes > 0).ToList();
            _barParts = string.Join(";", Parts.Select(p => $"{p.Minutes}|{p.ColorKey}"));
        }

        private readonly string _barParts;

        private static string Trips(int n) => n == 1 ? "1 trip" : $"{n} trips";

        public DriverEarningsDayDto Day { get; }
        public bool IsToday { get; }
        public string DayNumber { get; }
        public string Weekday { get; }
        public string Month { get; }
        public string DateText { get; }
        public string AmountText { get; }
        public string Formula { get; }
        public string Note { get; }
        public bool HasNote => Note.Length > 0;
        public bool IsProvisional { get; }
        public bool HasFigures { get; }
        public bool HasAmount { get; }
        public bool IsHourly { get; }
        public bool IsPerMile { get; }
        public bool HasRate { get; }
        public string RateGlyph { get; }
        public string RateChip { get; }
        public string SummaryText { get; }
        public string PaidTimeText { get; }
        public string MilesText { get; }
        public string TripsText { get; }
        public IReadOnlyList<EarningsPart> Parts { get; }

        // The detail is built only when the card is opened: a long period paints dozens of cards, and building
        // every bar and legend up front froze the phone (ANR with 40 days).
        public IReadOnlyList<EarningsPart> VisibleParts => IsExpanded ? Parts : Array.Empty<EarningsPart>();
        public string BarParts => IsExpanded ? _barParts : string.Empty;
        public bool ShowBar => IsExpanded && IsHourly && Parts.Count > 0;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(VisibleParts), nameof(BarParts), nameof(ShowBar))]
        private bool _isExpanded;

        [RelayCommand]
        private void Toggle() { if (HasFigures) IsExpanded = !IsExpanded; }
    }

    /// <summary>One part of a day's paid time: its legend line and its share of the bar.</summary>
    public sealed record EarningsPart(string Label, int Minutes, string ColorKey)
    {
        public string Text => EarningsText.Duration(Minutes);
    }

    /// <summary>
    /// One kind of pay in a period: the days paid at the same rate. The subtotals add up to the total
    /// exactly, because both are sums of the same day amounts.
    /// </summary>
    public sealed record EarningsGroupItem(string Glyph, string Title, string Detail, string AmountText);

    /// <summary>
    /// Settings › My pay (RE-115): the rate in force and what the driver earns, today by default, or
    /// any range. The server works every figure out; this only shows it. Asks when a period is chosen
    /// or the driver pulls to refresh, never on a timer.
    /// </summary>
    public sealed partial class EarningsViewModel : ObservableObject
    {
        /// <summary>Longer than this, the driver is told it may take a few minutes (no limit, the user's decision).</summary>
        public const int LongRangeDays = 31;

        private readonly IEarningsService _service;
        private CancellationTokenSource? _cts;

        public EarningsViewModel(IEarningsService service)
        {
            _service = service;
            RangeTo = DateTime.Today;
            RangeFrom = DateTime.Today.AddDays(-13);
        }

        public ObservableCollection<EarningsDayItem> Days { get; } = new();

        /// <summary>The period's pay by rate: hourly at $X, per mile at $Y… (only the kinds present).</summary>
        public ObservableCollection<EarningsGroupItem> Groups { get; } = new();

        [ObservableProperty] private string _period = "today";
        [ObservableProperty] private bool _isBusy;
        [ObservableProperty] private bool _isRefreshing;
        [ObservableProperty] private string? _error;
        [ObservableProperty] private string? _busyText;

        [ObservableProperty] private bool _hasRate;
        [ObservableProperty] private string _rateText = string.Empty;
        [ObservableProperty] private string _rateKind = string.Empty;
        [ObservableProperty] private string _rateSince = string.Empty;

        [ObservableProperty] private string _periodTitle = "Today";
        [ObservableProperty] private string _totalText = string.Empty;
        [ObservableProperty] private string _totalDetail = string.Empty;
        [ObservableProperty] private string? _totalNote;
        [ObservableProperty] private bool _hasResult;
        [ObservableProperty] private bool _isEmpty;

        [ObservableProperty] private DateTime _rangeFrom;
        [ObservableProperty] private DateTime _rangeTo;

        public bool IsCustomRange => Period == "range";
        public bool IsMultiDay => Period is "week" or "range";

        private bool _loaded;

        public async Task LoadIfNeededAsync()
        {
            if (_loaded) return;
            _loaded = true;
            await LoadAsync();
        }

        partial void OnPeriodChanged(string value)
        {
            OnPropertyChanged(nameof(IsCustomRange));
            OnPropertyChanged(nameof(IsMultiDay));
            if (value != "range") { _ = LoadAsync(); return; }
            // Dates: nothing until the driver presses Show my pay, never the previous period's figures.
            _cts?.Cancel();
            _fillVersion++;
            Days.Clear();
            Groups.Clear();
            HasResult = false;
            IsEmpty = false;
            Error = null;
        }

        [RelayCommand]
        private async Task RefreshAsync()
        {
            await LoadAsync();
            IsRefreshing = false;
        }

        [RelayCommand]
        private async Task ShowRangeAsync()
        {
            if (RangeTo < RangeFrom) (RangeFrom, RangeTo) = (RangeTo, RangeFrom);
            var days = (RangeTo - RangeFrom).Days + 1;
            if (days > LongRangeDays)
            {
                var page = Shell.Current?.CurrentPage;
                if (page is not null)
                {
                    var go = await page.DisplayAlert("Long period",
                        $"You chose {days} days. This can take several minutes to load. Do you want to continue?",
                        "Continue", "Cancel");
                    if (!go) return;
                }
            }
            await LoadAsync();
        }

        private (DateTime From, DateTime To, string Title) Window()
        {
            var today = DateTime.Today;
            switch (Period)
            {
                case "yesterday": return (today.AddDays(-1), today.AddDays(-1), "Yesterday");
                case "week":
                    var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
                    return (monday, today, "This week");
                case "range": return (RangeFrom.Date, RangeTo.Date, $"{EarningsText.LongDate(RangeFrom)} – {EarningsText.LongDate(RangeTo)}");
                default: return (today, today, "Today");
            }
        }

        private async Task LoadAsync()
        {
            _cts?.Cancel();
            var cts = _cts = new CancellationTokenSource();
            var (from, to, title) = Window();
            var long_ = (to - from).Days + 1 > LongRangeDays;

            IsBusy = true;
            BusyText = long_ ? "Loading a long period. This can take several minutes…" : null;
            Error = null;
            try
            {
                var result = await _service.GetAsync(from, to, cts.Token);
                if (cts.IsCancellationRequested) return;
                if (result is null)
                {
                    Error = "We couldn't load your pay. Check your connection and pull down to try again.";
                    HasResult = false;
                    return;
                }
                Show(result, title);
            }
            catch (OperationCanceledException) { }
            finally
            {
                if (_cts == cts) { IsBusy = false; BusyText = null; }
            }
        }

        private int _fillVersion;

        /// <summary>
        /// Paints the day cards a few at a time, letting the screen draw between batches: dozens of cards at once
        /// blocked the UI thread long enough for Android to report the app as not responding (40 days, RE-115).
        /// A newer load stops an older one.
        /// </summary>
        private async Task FillDaysAsync(List<EarningsDayItem> items, int version)
        {
            Days.Clear();
            const int batch = 6;
            for (var i = 0; i < items.Count; i++)
            {
                if (version != _fillVersion) return;
                Days.Add(items[i]);
                if ((i + 1) % batch == 0) await Task.Delay(16);
            }
        }

        private void Show(DriverEarningsDto r, string title)
        {
            HasRate = r.CurrentRate is not null;
            if (r.CurrentRate is { } rate)
            {
                RateText = EarningsText.Rate(rate.RateType, rate.Rate);
                RateKind = EarningsText.RateKind(rate.RateType);
                RateSince = $"Since {EarningsText.LongDate(rate.EffectiveFrom)}";
            }

            PeriodTitle = title;
            var items = r.Days.OrderByDescending(d => d.Date).Select(d => new EarningsDayItem(d, d.Date.Date == r.Today.Date)).ToList();
            if (!IsMultiDay && items.Count == 1) items[0].IsExpanded = items[0].HasFigures;
            _ = FillDaysAsync(items, ++_fillVersion);

            IsEmpty = r.Days.Count == 0;
            HasResult = true;
            TotalText = EarningsText.Money(r.TotalAmount);

            Groups.Clear();
            foreach (var g in r.Days.Where(d => d.Amount is not null && d.RateType is not null)
                         .GroupBy(d => (Type: d.RateType!.Value, Rate: d.Rate!.Value))
                         .OrderBy(g => g.Key.Type).ThenByDescending(g => g.Max(d => d.Date)))
            {
                var n = g.Count();
                var days = n == 1 ? "1 day" : $"{n} days";
                var units = g.Key.Type == DriverPayRateType.Hourly
                    ? $"{EarningsText.Duration(g.Sum(d => d.PaidMinutes))} paid"
                    : $"{EarningsText.Miles(g.Sum(d => d.PassengerMiles ?? 0))} with patients";
                Groups.Add(new EarningsGroupItem(
                    g.Key.Type == DriverPayRateType.PerMile ? "" : "",
                    $"{(g.Key.Type == DriverPayRateType.Hourly ? "Hourly" : "Per mile")} · {EarningsText.Rate(g.Key.Type, g.Key.Rate)}",
                    $"{days} · {units}",
                    EarningsText.Money(g.Sum(d => d.Amount!.Value))));
            }
            // Each day is paid on its own, to the cent; the total is the exact sum of those day amounts, and so is
            // each line below it. Said on screen, so nobody multiplies the period's hours by the rate instead.
            var paidDays = r.Days.Count(d => d.Amount is not null);
            TotalDetail = $"Sum of the {(paidDays == 1 ? "day" : $"{paidDays} days")} below · {(r.TotalTrips == 1 ? "1 trip" : $"{r.TotalTrips} trips")}";

            var notes = new List<string>();
            if (r.ProvisionalDays > 0) notes.Add(r.ProvisionalDays == 1 && !IsMultiDay
                ? "Provisional: counted up to now."
                : $"Includes {r.ProvisionalDays} provisional day{(r.ProvisionalDays == 1 ? "" : "s")}.");
            if (r.DaysWithoutAmount > 0 && IsMultiDay) notes.Add($"{r.DaysWithoutAmount} day{(r.DaysWithoutAmount == 1 ? " has" : "s have")} no amount yet.");
            TotalNote = notes.Count == 0 ? null : string.Join(" ", notes);
        }
    }
}
