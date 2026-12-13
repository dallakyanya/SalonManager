using System.Security.Cryptography;

namespace SalonManager.Helpers;

/// <summary>
/// Хеширование паролей алгоритмом PBKDF2 (встроен в .NET).
/// В базе хранится строка вида "итерации.соль.хеш", сам пароль нигде не сохраняется.
/// </summary>
public static class PasswordHasher
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 100_000;

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public static bool Verify(string password, string stored)
    {
        var parts = stored.Split('.');
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iterations))
            return false;

        var salt = Convert.FromBase64String(parts[1]);
        var expected = Convert.FromBase64String(parts[2]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);

        // сравнение за одинаковое время, чтобы по скорости ответа нельзя было подобрать хеш
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
