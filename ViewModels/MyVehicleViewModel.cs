using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Raphael.Driver.DTOs;
using Raphael.Driver.Services;

namespace Raphael.Driver.ViewModels
{
    /// <summary>How a maintenance status looks: its words and its theme colours (the same meaning as the Desktop).</summary>
    public sealed record MaintenanceLook(string Text, string ColorKey, string SoftKey, int Rank)
    {
        public static MaintenanceLook Of(string status) => status switch
        {
            "OVERDUE" => new("Overdue", "DangerColor", "DangerSoftColor", 5),
            "DUE" => new("Due now", "DangerColor", "DangerSoftColor", 4),
            "DUE_SOON" => new("Due soon", "WarnColor", "WarnSoftColor", 3),
            "SUSPECT" => new("Being checked", "WarnColor", "WarnSoftColor", 2),
            "OK" => new("Up to date", "OkColor", "OkSoftColor", 1),
            _ => new("No record yet", "SecondaryTextColor", "TintColor", 0)
        };
    }

    /// <summary>One item of the plan, with its text ready.</summary>
    public sealed class MaintenancePlanItem
    {
        private static readonly System.Globalization.CultureInfo Us = System.Globalization.CultureInfo.GetCultureInfo("en-US");

        public MaintenancePlanItem(VehicleMaintenanceItemDto i)
        {
            Title = i.Title;
            Look = MaintenanceLook.Of(i.Status);
            Interval = $"Every {i.IntervalMiles.ToString("N0", Us)} mi";

            if (i.MilesLeft is long left && i.NextDueOdometer is long next)
            {
                Headline = left >= 0
                    ? $"{left.ToString("N0", Us)} mi left" + (i.EstimatedDaysLeft is int d ? $" · about {Days(d)}" : string.Empty)
                    : $"{(-left).ToString("N0", Us)} mi past due";
                Next = $"Next at {next.ToString("N0", Us)} mi";
                // The bar is the share of the interval already driven; past due it is full.
                var used = Math.Clamp(i.IntervalMiles - left, 0, i.IntervalMiles);
                Bar = $"{used}|{Look.ColorKey};{i.IntervalMiles - used}|SeparatorColor";
            }
            else
            {
                Headline = i.Status == "SUSPECT"
                    ? "The office is checking the odometer reading."
                    : "The office has not recorded a service yet.";
                Next = string.Empty;
                Bar = string.Empty;
            }

            Last = i.LastServiceOn is DateTime on && i.LastServiceOdometer is long at
                ? $"Last done {on.ToString("MMM d, yyyy", Us)} at {at.ToString("N0", Us)} mi" + (i.LastServiceEstimated ? " (estimated)" : string.Empty)
                : string.Empty;
        }

        private static string Days(int d) => d <= 0 ? "today" : d == 1 ? "1 day" : $"{d} days";

        public string Title { get; }
        public MaintenanceLook Look { get; }
        public string Interval { get; }
        public string Headline { get; }
        public string Next { get; }
        public bool HasNext => Next.Length > 0;
        public string Bar { get; }
        public bool HasBar => Bar.Length > 0;
        public string Last { get; }
        public bool HasLast => Last.Length > 0;
    }

    /// <summary>One item of a visit, with its mark.</summary>
    public sealed record MaintenanceVisitLine(string Text, string Glyph, string ColorKey);

    /// <summary>One visit to the shop in the history.</summary>
    public sealed class MaintenanceVisitItem
    {
        private static readonly System.Globalization.CultureInfo Us = System.Globalization.CultureInfo.GetCultureInfo("en-US");

        public MaintenanceVisitItem(MyMaintenanceVisitDto v, bool isLast)
        {
            Day = v.PerformedOn.Day.ToString(Us);
            Month = v.PerformedOn.ToString("MMM", Us).ToUpperInvariant();
            Year = v.PerformedOn.Year.ToString(Us);
            Title = v.IsBaseline ? "Plan starting point" : v.Items.Count == 1 ? "1 service" : $"{v.Items.Count} services";
            Odometer = $"{v.Odometer.ToString("N0", Us)} mi";
            // A starting point is not a service done: a flag in grey, never the green check.
            Items = v.Items.Select(t => new MaintenanceVisitLine(t, v.IsBaseline ? "" : "", v.IsBaseline ? "SecondaryTextColor" : "OkColor")).ToList();
            IsBaseline = v.IsBaseline;
            IsEstimated = v.IsEstimated;
            IsLast = isLast;
        }

        public string Day { get; }
        public string Month { get; }
        public string Year { get; }
        public string Title { get; }
        public string Odometer { get; }
        public IReadOnlyList<MaintenanceVisitLine> Items { get; }
        public bool IsBaseline { get; }
        public bool IsEstimated { get; }

        public string DotColorKey => IsBaseline ? "TertiaryTextColor" : "AccentColor";

        /// <summary>The last of the list: no line goes down from its dot.</summary>
        public bool IsLast { get; }
        public bool HasLine => !IsLast;
    }

    /// <summary>
    /// Settings › Work › MY VEHICLE (RE-115): the van of today, where each item of its plan stands, and the visits
    /// to the shop. Read only: the driver never registers a service. Asked when opened and on pull to refresh.
    /// </summary>
    public sealed partial class MyVehicleViewModel : ObservableObject
    {
        private static readonly System.Globalization.CultureInfo Us = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        private readonly IMaintenanceService _service;
        private bool _loaded;

        public MyVehicleViewModel(IMaintenanceService service) => _service = service;

        public ObservableCollection<MaintenancePlanItem> Plan { get; } = new();
        public ObservableCollection<MaintenanceVisitItem> Visits { get; } = new();

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsPlan), nameof(IsHistory))]
        private string _tab = "plan";
        public bool IsPlan => Tab == "plan";
        public bool IsHistory => Tab == "history";

        [ObservableProperty] private bool _isRefreshing;
        [ObservableProperty] private bool _isLoading;
        [ObservableProperty] private bool _hasVehicle;
        [ObservableProperty] private bool _hasPlan;
        [ObservableProperty] private string? _error;
        [ObservableProperty] private string _vehicleName = string.Empty;
        [ObservableProperty] private string _odometerText = string.Empty;
        [ObservableProperty] private string _readingText = string.Empty;
        [ObservableProperty] private MaintenanceLook _look = MaintenanceLook.Of(string.Empty);
        [ObservableProperty] private string _summary = string.Empty;
        [ObservableProperty] private string _historyNote = string.Empty;
        [ObservableProperty] private bool _hasOlder;
        [ObservableProperty] private bool _showAll;
        [ObservableProperty] private bool _noVisits;
        [ObservableProperty] private bool _noVehicle;

        public async Task LoadIfNeededAsync()
        {
            if (_loaded) return;
            _loaded = true;
            await LoadAsync();
        }

        [RelayCommand]
        private async Task Refresh()
        {
            try { await LoadAsync(); } finally { IsRefreshing = false; }
        }

        [RelayCommand]
        private async Task ShowOlder()
        {
            ShowAll = true;
            await LoadAsync();
        }

        private async Task LoadAsync()
        {
            if (IsLoading) return;
            IsLoading = true;
            Error = null;
            try
            {
                var r = await _service.GetMyVehicleAsync(ShowAll);
                if (r is null) { Error = "Could not load your vehicle. Check your connection and pull down to try again."; return; }
                Show(r);
            }
            finally { IsLoading = false; }
        }

        private void Show(MyVehicleDetailDto r)
        {
            HasVehicle = r.VehicleId is not null;
            NoVehicle = !HasVehicle;
            VehicleName = r.VehicleName ?? "—";
            OdometerText = r.Odometer is long o ? $"{o.ToString("N0", Us)} mi" : "—";
            ReadingText = r.OdometerAtUtc is DateTime at ? $"Odometer read {at.ToLocalTime().ToString("MMM d, yyyy", Us)}" : "No odometer reading yet";

            Plan.Clear();
            foreach (var i in r.Items) Plan.Add(new MaintenancePlanItem(i));
            HasPlan = Plan.Count > 0;
            Look = MaintenanceLook.Of(HasPlan ? r.WorstStatus : string.Empty);
            var attention = Plan.Count(p => p.Look.Rank >= 3);
            var ok = Plan.Count(p => p.Look.Rank == 1);
            Summary = !HasPlan ? "Your company has no maintenance plan for this vehicle yet."
                : attention == 0 ? $"All {ok} items up to date"
                : $"{attention} need attention · {ok} up to date";

            Visits.Clear();
            for (var i = 0; i < r.Visits.Count; i++) Visits.Add(new MaintenanceVisitItem(r.Visits[i], i == r.Visits.Count - 1));
            NoVisits = Visits.Count == 0;
            HasOlder = r.HasOlder;
            HistoryNote = r.HistorySince is DateTime since ? $"Since {since.ToString("MMM d, yyyy", Us)}" : "Whole history";
        }
    }
}
