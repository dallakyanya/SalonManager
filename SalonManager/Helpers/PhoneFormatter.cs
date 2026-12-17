namespace SalonManager.Helpers;

/// <summary>Приводит телефон к виду +7XXXXXXXXXX, чтобы один номер не записали по-разному.</summary>
public static class PhoneFormatter
{
    /// <returns>Номер в едином формате или null, если это не российский телефон.</returns>
    public static string? Normalize(string? input)
    {
        var digits = new string((input ?? "").Where(char.IsDigit).ToArray());
        return digits.Length switch
        {
            10 => "+7" + digits,
            11 when digits[0] is '7' or '8' => "+7" + digits[1..],
            _ => null
        };
    }

    /// <summary>Для вывода на экран: +7 (913) 000-00-01.</summary>
    public static string Display(string? phone) =>
        phone is { Length: 12 }
            ? $"+7 ({phone[2..5]}) {phone[5..8]}-{phone[8..10]}-{phone[10..]}"
            : phone ?? "";
}
