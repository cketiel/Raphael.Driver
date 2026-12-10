using Microsoft.Maui.Controls.Shapes;
using Raphael.Driver.DTOs;
using Raphael.Driver.Helpers;
using Raphael.Driver.Services;

namespace Raphael.Driver.Controls
{
    /// <summary>
    /// Settings › Account › MY PAY (RE-115): the rate in force and today's amount at a glance; a tap
    /// opens <see cref="Views.EarningsPage"/>. Asks when shown, at most once a minute.
    /// </summary>
    public sealed class EarningsCard : ContentView
    {
        private static readonly TimeSpan Fresh = TimeSpan.FromSeconds(60);
        private static DriverEarningsDto? _last;
        private static DateTime _lastAt;

        private readonly Label _rate = new() { FontSize = 16, FontAttributes = FontAttributes.Bold };
        private readonly Label _rateKind = new() { FontSize = 12.5 };
        private readonly Label _todayCaption = new() { FontSize = 12.5, Text = "Today" };
        private readonly Label _todayAmount = new() { FontSize = 20, FontAttributes = FontAttributes.Bold, HorizontalOptions = LayoutOptions.End };
        private readonly Label _todayLine = new() { FontSize = 13 };
        private IEarningsService? _service;
        private bool _loading;

        /// <summary>Sign-out: the next driver on this phone never sees this one's pay.</summary>
        public static void Forget() { _last = null; _lastAt = default; }

        public EarningsCard()
        {
            var glyph = new Label { FontFamily = "FontAwesomeSolid", FontSize = 17, Text = "", HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
            glyph.SetDynamicResource(Label.TextColorProperty, "AccentColor");
            var icon = new Border { WidthRequest = 40, HeightRequest = 40, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 20 }, Content = glyph };
            icon.SetDynamicResource(BackgroundColorProperty, "TintColor");
            _rate.SetDynamicResource(Label.TextColorProperty, "InkColor");
            _rateKind.SetDynamicResource(Label.TextColorProperty, "SecondaryTextColor");
            _todayCaption.SetDynamicResource(Label.TextColorProperty, "SecondaryTextColor");
            _todayAmount.SetDynamicResource(Label.TextColorProperty, "InkColor");
            _todayLine.SetDynamicResource(Label.TextColorProperty, "SecondaryTextColor");
            var chevron = new Label { Text = "", FontFamily = "FontAwesomeSolid", FontSize = 13, VerticalOptions = LayoutOptions.Center };
            chevron.SetDynamicResource(Label.TextColorProperty, "TertiaryTextColor");

            var head = new Grid { ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star) }, ColumnSpacing = 12 };
            head.Add(icon, 0);
            head.Add(new VerticalStackLayout { Spacing = 1, VerticalOptions = LayoutOptions.Center, Children = { _rate, _rateKind } }, 1);

            var line = new BoxView { HeightRequest = 1, Margin = new Thickness(0, 10) };
            line.SetDynamicResource(BoxView.ColorProperty, "SeparatorColor");

            var today = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto) }, ColumnSpacing = 10 };
            today.Add(new VerticalStackLayout { Spacing = 1, VerticalOptions = LayoutOptions.Center, Children = { _todayCaption, _todayLine } }, 0);
            today.Add(_todayAmount, 1);
            today.Add(chevron, 2);

            var frame = new Border
            {
                Padding = new Thickness(14, 12), StrokeThickness = 1.5, StrokeShape = new RoundRectangle { CornerRadius = 14 },
                Content = new VerticalStackLayout { Children = { head, line, today } }
            };
            frame.SetDynamicResource(BackgroundColorProperty, "CardBackgroundColor");
            frame.SetDynamicResource(Border.StrokeProperty, "SeparatorColor");
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) =>
            {
                try { await Shell.Current.GoToAsync(nameof(Views.EarningsPage)); } catch (Exception) { }
            };
            frame.GestureRecognizers.Add(tap);
            SemanticProperties.SetDescription(frame, "My pay");

            Content = frame;
            Loaded += OnLoaded;
        }

        private async void OnLoaded(object? sender, EventArgs e)
        {
            Show();
            _service ??= Handler?.MauiContext?.Services.GetService<IEarningsService>();
            if (_service is null || _loading || DateTime.UtcNow - _lastAt < Fresh) return;
            _loading = true;
            try
            {
                var today = DateTime.Today;
                var result = await _service.GetAsync(today, today);
                if (result is not null)
                {
                    _last = result;
                    _lastAt = DateTime.UtcNow;
                }
            }
            catch (Exception) { }
            finally { _loading = false; }
            Show();
        }

        private void Show()
        {
            if (_last is null)
            {
                _rate.Text = "My pay";
                _rateKind.Text = "Your pay rate and what you earn each day";
                _todayAmount.Text = string.Empty;
                _todayLine.Text = "Tap to see it";
                return;
            }

            if (_last.CurrentRate is { } rate)
            {
                _rate.Text = EarningsText.Rate(rate.RateType, rate.Rate);
                _rateKind.Text = $"{EarningsText.RateKind(rate.RateType)} · Since {EarningsText.LongDate(rate.EffectiveFrom)}";
            }
            else
            {
                _rate.Text = "No pay rate on file";
                _rateKind.Text = "Please ask the office";
            }

            var day = _last.Days.FirstOrDefault(d => d.Date.Date == _last.Today.Date);
            if (day is null)
            {
                _todayAmount.Text = string.Empty;
                _todayLine.Text = "No workday today";
                return;
            }

            _todayAmount.Text = day.Amount is decimal a ? EarningsText.Money(a) : string.Empty;
            _todayLine.Text = day.State switch
            {
                DriverEarningsDayState.Provisional when day.Amount != null => "Provisional · counted up to now",
                DriverEarningsDayState.Final when day.Amount != null => "Final",
                DriverEarningsDayState.NotStarted => "Your workday has not started",
                DriverEarningsDayState.Calculating => "Being worked out · ready in a few minutes",
                DriverEarningsDayState.Unavailable => "Not available yet · tap for details",
                _ => "No pay rate for today · ask the office"
            };
        }
    }
}
