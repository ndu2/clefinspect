using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Styling;
using ndu.ClefInspect.ViewModel.ClefView;

namespace ndu.ClefInspect.Avalonia.Converters
{
    /// <summary>
    /// Maps a <see cref="ClefLineViewModel.LevelCategories"/> and the element's theme variant to the
    /// matching <c>Level...BackgroundBrush</c> resource of <c>App.axaml</c>. The theme variant is an input
    /// so that the binding re-evaluates when the theme changes.
    /// </summary>
    public sealed class LevelBackgroundConverter : IMultiValueConverter
    {
        public static readonly LevelBackgroundConverter Instance = new();

        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values.Count == 2
                && values[0] is ClefLineViewModel.LevelCategories category
                && values[1] is ThemeVariant variant
                && Application.Current is { } app
                && app.TryGetResource($"Level{category}BackgroundBrush", variant, out object? brush))
            {
                return brush;
            }
            return null;
        }
    }
}
