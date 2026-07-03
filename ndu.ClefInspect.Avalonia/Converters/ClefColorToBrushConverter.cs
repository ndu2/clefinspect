using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using ndu.ClefInspect.Model;

namespace ndu.ClefInspect.Avalonia.Converters
{
    /// <summary>Converts the neutral <see cref="ClefColor"/> from the view-models into an Avalonia brush.</summary>
    public sealed class ClefColorToBrushConverter : IValueConverter
    {
        public static readonly ClefColorToBrushConverter Instance = new();

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is ClefColor c ? new SolidColorBrush(Color.FromArgb(c.A, c.R, c.G, c.B)) : null;

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
