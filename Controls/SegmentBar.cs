using Microsoft.Maui.Controls.Shapes;

namespace Raphael.Driver.Controls
{
    /// <summary>
    /// RE-115: one bar split in proportion to its parts (the paid time of a day), each in a theme colour.
    /// Parts are given as "value|ColorKey;value|ColorKey"; a part of 0 takes no room.
    /// </summary>
    public sealed class SegmentBar : ContentView
    {
        public static readonly BindableProperty PartsProperty =
            BindableProperty.Create(nameof(Parts), typeof(string), typeof(SegmentBar), string.Empty,
                propertyChanged: (b, _, _) => ((SegmentBar)b).Render());

        public string Parts
        {
            get => (string)GetValue(PartsProperty);
            set => SetValue(PartsProperty, value);
        }

        public SegmentBar() => HeightRequest = 10;

        private void Render()
        {
            var grid = new Grid { ColumnSpacing = 2 };
            var col = 0;
            foreach (var part in (Parts ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var bits = part.Split('|');
                if (bits.Length != 2 || !double.TryParse(bits[0], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out var value) || value <= 0) continue;
                grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(value, GridUnitType.Star)));
                var box = new BoxView();
                box.SetDynamicResource(BoxView.ColorProperty, bits[1]);
                grid.Add(box, col++);
            }
            Content = new Border
            {
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 5 },
                Content = grid
            };
        }
    }
}
