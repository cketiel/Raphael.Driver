using Microsoft.Maui.Controls.Shapes;
using Raphael.Driver.DTOs;
using Raphael.Driver.Services;
using Raphael.Driver.ViewModels;

namespace Raphael.Driver.Controls
{
    /// <summary>
    /// Settings › Work › MY VEHICLE (RE-115): today's van, its worst maintenance status and the next item due; a tap
    /// opens <see cref="Views.MyVehiclePage"/>. Always shown (unlike the Dashboard warning, which appears only when
    /// something needs attention). Asks when shown, at most once a minute.
    /// </summary>
    public sealed class MyVehicleCard : ContentView
    {
        private static readonly TimeSpan Fresh = TimeSpan.FromSeconds(60);
        private static readonly System.Globalization.CultureInfo Us = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        private static MyVehicleDetailDto? _last;
        private static DateTime _lastAt;

        private readonly Label _name = new() { FontSize = 16, FontAttributes = FontAttributes.Bold };
        private readonly Label _line = new() { FontSize = 12.5 };
        private readonly Label _chipText = new() { FontSize = 11.5, FontAttributes = FontAttributes.Bold };
        private readonly Border _chip = new() { Padding = new Thickness(9, 3), StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 9 }, VerticalOptions = LayoutOptions.Center };
        private IMaintenanceService? _service;
        private bool _loading;

        /// <summary>Sign-out: the next driver on this phone never sees this one's van.</summary>
        public static void Forget() { _last = null; _lastAt = default; }

        public MyVehicleCard()
        {
            var glyph = new Label { FontFamily = "FontAwesomeSolid", FontSize = 17, Text = "", HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
            glyph.SetDynamicResource(Label.TextColorProperty, "AccentColor");
            var icon = new Border { WidthRequest = 40, HeightRequest = 40, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 20 }, Content = glyph };
            icon.SetDynamicResource(BackgroundColorProperty, "TintColor");
            _name.SetDynamicResource(Label.TextColorProperty, "InkColor");
            _line.SetDynamicResource(Label.TextColorProperty, "SecondaryTextColor");
            _chip.Content = _chipText;
            _chip.IsVisible = false;
            var chevron = new Label { Text = "", FontFamily = "FontAwesomeSolid", FontSize = 13, VerticalOptions = LayoutOptions.Center };
            chevron.SetDynamicResource(Label.TextColorProperty, "TertiaryTextColor");

            var grid = new Grid { ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto) }, ColumnSpacing = 12 };
            grid.Add(icon, 0);
            grid.Add(new VerticalStackLayout { Spacing = 1, VerticalOptions = LayoutOptions.Center, Children = { _name, _line } }, 1);
            grid.Add(_chip, 2);
            grid.Add(chevron, 3);

            var frame = new Border { Padding = new Thickness(14, 12), StrokeThickness = 1.5, StrokeShape = new RoundRectangle { CornerRadius = 14 }, Content = grid };
            frame.SetDynamicResource(BackgroundColorProperty, "CardBackgroundColor");
            frame.SetDynamicResource(Border.StrokeProperty, "SeparatorColor");
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) =>
            {
                try { await Shell.Current.GoToAsync(nameof(Views.MyVehiclePage)); } catch (Exception) { }
            };
            frame.GestureRecognizers.Add(tap);
            SemanticProperties.SetDescription(frame, "My vehicle");

            Content = frame;
            Loaded += OnLoaded;
        }

        private async void OnLoaded(object? sender, EventArgs e)
        {
            Show();
            _service ??= Handler?.MauiContext?.Services.GetService<IMaintenanceService>();
            if (_service is null || _loading || DateTime.UtcNow - _lastAt < Fresh) return;
            _loading = true;
            try
            {
                var answer = await _service.GetMyVehicleAsync(false);
                if (answer is not null) { _last = answer; _lastAt = DateTime.UtcNow; }
                Show();
            }
            finally { _loading = false; }
        }

        private void Show()
        {
            var r = _last;
            if (r is null) { _name.Text = "My vehicle"; _line.Text = "Maintenance plan and service history"; _chip.IsVisible = false; return; }
            if (r.VehicleId is null) { _name.Text = "My vehicle"; _line.Text = "No vehicle assigned to you today"; _chip.IsVisible = false; return; }

            _name.Text = r.VehicleName ?? "My vehicle";
            // The most urgent item that has a figure; otherwise the odometer.
            var next = r.Items.Where(i => i.MilesLeft is not null).OrderBy(i => i.MilesLeft).FirstOrDefault();
            _line.Text = next is null
                ? (r.Odometer is long o ? $"{o.ToString("N0", Us)} mi" : "Maintenance plan and service history")
                : next.MilesLeft < 0
                    ? $"{next.Title}: {(-next.MilesLeft!.Value).ToString("N0", Us)} mi past due"
                    : $"Next: {next.Title} in {next.MilesLeft!.Value.ToString("N0", Us)} mi";

            _chip.IsVisible = r.Items.Count > 0;
            if (!_chip.IsVisible) return;
            var look = MaintenanceLook.Of(r.WorstStatus);
            _chipText.Text = look.Text;
            _chipText.SetDynamicResource(Label.TextColorProperty, look.ColorKey);
            _chip.SetDynamicResource(BackgroundColorProperty, look.SoftKey);
        }
    }
}
