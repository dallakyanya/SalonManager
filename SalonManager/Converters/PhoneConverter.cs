using System.Globalization;
using System.Windows.Data;
using SalonManager.Helpers;

namespace SalonManager.Converters;

public class PhoneConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        PhoneFormatter.Display(value as string);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
