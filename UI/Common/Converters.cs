using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace ShadowCursor.UI.Common;

public class StringToVisibilityConverter : IValueConverter
{
    public bool CollapseWhenEmpty { get; set; } = true;

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var hasContent = !string.IsNullOrWhiteSpace(value as string);
        if (hasContent)
        {
            return Visibility.Visible;
        }

        return CollapseWhenEmpty ? Visibility.Collapsed : Visibility.Hidden;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotImplementedException();
}
