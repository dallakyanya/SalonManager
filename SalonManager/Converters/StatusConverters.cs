using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using SalonManager.Models.Enums;

namespace SalonManager.Converters;

/// <summary>Название статуса записи.</summary>
public class StatusToTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        AppointmentStatus.Scheduled => "Запланирована",
        AppointmentStatus.Completed => "Выполнена",
        AppointmentStatus.Cancelled => "Отменена",
        AppointmentStatus.NoShow => "Не пришёл",
        _ => ""
    };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Цвет записи в журнале.</summary>
public class StatusToBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        new SolidColorBrush(value switch
        {
            AppointmentStatus.Scheduled => Color.FromRgb(0xCF, 0xEA, 0xEE),
            AppointmentStatus.Completed => Color.FromRgb(0xD5, 0xEC, 0xD4),
            AppointmentStatus.NoShow => Color.FromRgb(0xF8, 0xD9, 0xD6),
            _ => Color.FromRgb(0xE6, 0xE6, 0xE6)
        });

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
