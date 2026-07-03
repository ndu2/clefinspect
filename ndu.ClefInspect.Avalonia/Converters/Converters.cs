using System.Globalization;
using Avalonia.Data.Converters;

namespace ndu.ClefInspect.Avalonia.Converters
{
    /// <summary>true -&gt; false and vice-versa. Used to disable filter editing while "show filtered" is on.</summary>
    public sealed class InverseBoolConverter : IValueConverter
    {
        public static readonly InverseBoolConverter Instance = new();

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is bool b ? !b : true;

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is bool b ? !b : false;
    }

    /// <summary>Formats a string with a parameter pattern, e.g. "Hide All Entries with Id {0}".</summary>
    public sealed class StringFormatConverter : IValueConverter
    {
        public static readonly StringFormatConverter Instance = new();

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => parameter is string fmt && value != null ? string.Format(culture, fmt, value) : value;

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
