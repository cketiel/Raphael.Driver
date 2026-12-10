using System.Globalization;

namespace Raphael.Driver.Converters
{
    /// <summary>
    /// A theme colour key ("OkColor") to its brush, read from the current theme each time (RE-115: the legend dots
    /// of MY PAY, and MY VEHICLE's status chips), read from the current theme each time.
    /// </summary>
    public sealed class ResourceBrushConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var color = value is string key && Application.Current?.Resources.TryGetValue(key, out var found) == true && found is Color c
                ? c : Colors.Gray;
            // A Color for TextColor/BackgroundColor, a Brush for Fill/Background.
            return targetType == typeof(Color) ? color : new SolidColorBrush(color);
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
