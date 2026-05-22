using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace Orientir.Desktop.Services;

public sealed class BooleanToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var isSelected = value is true;
        var mode = parameter as string;

        if (mode == "MenuSelection")
        {
            return isSelected
                ? System.Windows.Application.Current.FindResource("SurfaceBrush")
                : Brushes.Transparent;
        }

        return isSelected
            ? System.Windows.Application.Current.FindResource("ButtonBrush")
            : Brushes.Transparent;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
