using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace SalonManager.Helpers;

/// <summary>Правила проверки полей для атрибута [CustomValidation].</summary>
public static class FieldRules
{
    public static decimal? ToNumber(string? text) =>
        decimal.TryParse(text?.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n)
            ? n : null;

    public static ValidationResult? Phone(string? value, ValidationContext _) =>
        Check(PhoneFormatter.Normalize(value) != null, "Например: 913 000-00-01");

    public static ValidationResult? Percent(string? value, ValidationContext _) =>
        Check(ToNumber(value) is >= 0 and <= 100, "Число от 0 до 100");

    public static ValidationResult? Price(string? value, ValidationContext _) =>
        Check(ToNumber(value) is > 0 and < 1_000_000, "Цена больше нуля");

    public static ValidationResult? PastDate(DateTime? value, ValidationContext _) =>
        Check(value == null || value < DateTime.Today, "Дата не может быть в будущем");

    private static ValidationResult? Check(bool ok, string message) =>
        ok ? ValidationResult.Success : new ValidationResult(message);
}
