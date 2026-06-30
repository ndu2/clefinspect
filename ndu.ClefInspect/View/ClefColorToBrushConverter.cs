using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using ndu.ClefInspect.Model;

namespace ndu.ClefInspect.View
{
    public static class ClefColorBrush
    {
        public static SolidColorBrush ToBrush(ClefColor c)
            => new(Color.FromArgb(c.A, c.R, c.G, c.B));

        public static ClefColor ToClefColor(Brush? brush)
            => brush is SolidColorBrush s
                ? new ClefColor(s.Color.A, s.Color.R, s.Color.G, s.Color.B)
                : ClefColor.GrayText;
    }

    public class ClefColorToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is ClefColor c ? ClefColorBrush.ToBrush(c) : DependencyProperty.UnsetValue;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
