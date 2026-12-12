using System.Globalization;
using System.Windows.Data;

namespace Companion.Desktop.Features.Review;

public sealed class IndiaTimeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is string instant
            ? ReviewViewModel.IndiaTime(instant)
            : "—";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
