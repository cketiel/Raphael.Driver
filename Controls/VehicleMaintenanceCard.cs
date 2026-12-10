using System.Collections.Specialized;
using Microsoft.Maui.Controls.Shapes;
using Raphael.Driver.DTOs;
using Raphael.Driver.Services;

namespace Raphael.Driver.Controls
{
    /// <summary>
    /// MY VEHICLE on the Dashboard (RE-112): the maintenance the van of today needs — due soon, due now or overdue.
    /// Hidden when nothing is pending. Read only: it only tells the driver to let the office know; nothing is blocked.
    /// </summary>
    /// <remarks>
    /// It asks the server once per session and again only on a signal: a maintenance notification arriving on the
    /// phone, or the answer the Pull-out already got with the new odometer. Never on every return to the Dashboard.
    /// </remarks>
    public sealed class VehicleMaintenanceCard : ContentView
    {
        private const string EventPrefix = "VEHICLE_MAINTENANCE_";

        // The store rebuilds its whole list on every change: only a maintenance notification never seen before is a
        // signal, and the ones already on the phone when the card first looks are not.
        private static readonly HashSet<string> Seen = new();
        private static bool _seeded;
        private static Task? _pending;

        private readonly Label _glyph = new() { FontFamily = "FontAwesomeSolid", FontSize = 18, Text = "", HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        private readonly Label _title = new() { FontSize = 16, FontAttributes = FontAttributes.Bold };
        private readonly Label _line = new() { FontSize = 13, MaxLines = 2, LineBreakMode = LineBreakMode.TailTruncation };
        private readonly Border _frame;
        private IMaintenanceService? _service;
        private NotificationStore? _store;

        public VehicleMaintenanceCard()
        {
            IsVisible = false;
            var icon = new Border { WidthRequest = 40, HeightRequest = 40, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 20 }, Content = _glyph };
            icon.SetDynamicResource(BackgroundColorProperty, "WarnSoftColor");
            _glyph.SetDynamicResource(Label.TextColorProperty, "WarnColor");
            _title.SetDynamicResource(Label.TextColorProperty, "InkColor");
            _line.SetDynamicResource(Label.TextColorProperty, "SecondaryTextColor");
            var chevron = new Label { Text = "", FontFamily = "FontAwesomeSolid", FontSize = 14, VerticalOptions = LayoutOptions.Center };
            chevron.SetDynamicResource(Label.TextColorProperty, "TertiaryTextColor");

            var row = new Grid { ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) }, ColumnSpacing = 12 };
            row.Add(icon, 0);
            row.Add(new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { _title, _line } }, 1);
            row.Add(chevron, 2);

            _frame = new Border { Padding = new Thickness(14, 12), StrokeThickness = 1.5, StrokeShape = new RoundRectangle { CornerRadius = 12 }, Content = row };
            _frame.SetDynamicResource(BackgroundColorProperty, "CardBackgroundColor");
            _frame.SetDynamicResource(Border.StrokeProperty, "WarnColor");
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await OpenAsync();
            _frame.GestureRecognizers.Add(tap);
            SemanticProperties.SetDescription(_frame, "Maintenance of my vehicle");
            Content = _frame;

            // Resolved here, not on Loaded: hidden at first, the card may never be laid out to raise Loaded.
            _service = ServiceHelper.GetService<IMaintenanceService>();
            _store = ServiceHelper.GetService<NotificationStore>();
            Attach();
            Loaded += (_, _) => Attach();
            Unloaded += (_, _) => Detach();
        }

        private void Attach()
        {
            Detach();
            if (_service != null) _service.Changed += OnChanged;
            if (_store != null) _store.Items.CollectionChanged += OnNotifications;
            if (!_seeded && _store != null)
            {
                _seeded = true;
                foreach (var n in _store.Items.Where(IsMaintenance)) Seen.Add(n.Id.ToString());
            }
            Show();
            // Asked until an answer arrives: a request that failed (no signal, right after signing in) is retried
            // the next time the Dashboard shows, instead of leaving the warning hidden for the whole session.
            if (_service != null && _service.Last is null) Ask();
        }

        private void Detach()
        {
            if (_service != null) _service.Changed -= OnChanged;
            if (_store != null) _store.Items.CollectionChanged -= OnNotifications;
        }

        private void OnChanged(object? sender, EventArgs e) => MainThread.BeginInvokeOnMainThread(Show);

        /// <summary>A maintenance warning just arrived: the state changed on the server, ask once.</summary>
        private void OnNotifications(object? sender, NotifyCollectionChangedEventArgs e)
        {
            var fresh = false;
            foreach (var n in e.NewItems?.OfType<NotificationDto>().Where(IsMaintenance) ?? [])
                fresh |= Seen.Add(n.Id.ToString());
            if (fresh) Ask();
        }

        /// <summary>One request at a time: a rebuild that adds several warnings asks once.</summary>
        private void Ask()
        {
            if (_service is null || _pending is { IsCompleted: false }) return;
            _pending = _service.GetMineAsync();
        }

        /// <summary>Sign-out: the next driver on this phone starts clean.</summary>
        public static void Forget()
        {
            Seen.Clear();
            _seeded = false;
            _pending = null;
        }

        private static bool IsMaintenance(NotificationDto n) =>
            n.BusinessEventCode?.StartsWith(EventPrefix, StringComparison.OrdinalIgnoreCase) == true;

        private void Show()
        {
            var answer = _service?.Last;
            var items = answer?.Items ?? [];
            IsVisible = items.Count > 0;
            if (items.Count == 0) return;

            var overdue = items.Any(i => i.Status == "OVERDUE");
            var due = items.Any(i => i.Status == "DUE");
            _title.Text = overdue ? "Maintenance overdue" : due ? "Maintenance due" : "Maintenance coming up";
            _line.Text = $"{answer!.VehicleName}: " + string.Join(", ", items.Select(i => i.Title));
            var color = overdue ? "DangerColor" : "WarnColor";
            _frame.SetDynamicResource(Border.StrokeProperty, color);
            _glyph.SetDynamicResource(Label.TextColorProperty, color);
        }

        // RE-115: the warning opens MY VEHICLE (plan and history) instead of a dialog.
        private static async Task OpenAsync()
        {
            try { await Shell.Current.GoToAsync(nameof(Views.MyVehiclePage)); } catch (Exception) { }
        }
    }
}
