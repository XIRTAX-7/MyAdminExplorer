using System.Globalization;
using System.Security.Cryptography;

namespace MyAdminExplorer.Services;

public class Pbkdf2PasswordHasher : IPasswordHasher
{
    public const string Prefix = "pbkdf2:";
    private const string CurrentPrefix = Prefix + "sha256$";
    private const int Iterations = 600_000;
    private const int SaltSize = 16;
    private const int KeySize = 32;

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
        return FormattableString.Invariant($"{CurrentPrefix}{Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}");
    }

    public bool Verify(string password, string storedHash)
    {
        if (password is null || storedHash is not { Length: <= 128 } ||
            !storedHash.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        // В версии 2 Rfc2898DeriveBytes использовал SHA-1 и не записывал имя алгоритма.
        var legacy = IsLegacyHash(storedHash);
        var parts = storedHash[(legacy ? Prefix.Length : CurrentPrefix.Length)..].Split('$');
        Span<byte> salt = stackalloc byte[SaltSize];
        Span<byte> expected = stackalloc byte[KeySize];
        if (parts.Length != 3 ||
            !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var iterations) ||
            iterations is <= 0 or > 2_000_000 ||
            !Convert.TryFromBase64String(parts[1], salt, out var saltLength) || saltLength != SaltSize ||
            !Convert.TryFromBase64String(parts[2], expected, out var keyLength) || keyLength != KeySize)
        {
            return false;
        }

        var algorithm = legacy ? HashAlgorithmName.SHA1 : HashAlgorithmName.SHA256;
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, algorithm, KeySize);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    public bool IsLegacyHash(string storedHash) =>
        storedHash?.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) == true &&
        !storedHash.StartsWith(CurrentPrefix, StringComparison.OrdinalIgnoreCase);
}
