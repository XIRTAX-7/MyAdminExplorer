#nullable enable
using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;

namespace MyAdminExplorer.Services;

public sealed class Argon2PasswordHasher : IPasswordHasher
{
    // Второй рекомендуемый профиль RFC 9106. Не принимаем параметры затрат из данных пользователя.
    public const string Prefix = "$argon2id$v=19$m=65536,t=3,p=4$";
    private const int SaltLength = 16;
    private const int KeyLength = 32;

    public static byte[] DeriveKey(string password, byte[] salt)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        ArgumentNullException.ThrowIfNull(salt);
        if (salt.Length != SaltLength)
            throw new ArgumentException("Требуется 16 байт соли Argon2id.", nameof(salt));

        var utf8 = Encoding.UTF8.GetBytes(password);
        try
        {
            using var argon = new Argon2id(utf8)
            {
                Salt = salt,
                MemorySize = 65536,
                Iterations = 3,
                DegreeOfParallelism = 4
            };
            return argon.GetBytes(KeyLength);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(utf8);
        }
    }

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltLength);
        var key = DeriveKey(password, salt);
        try
        {
            return $"{Prefix}{Encode(salt)}${Encode(key)}";
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    public bool Verify(string password, string storedHash)
    {
        if (string.IsNullOrEmpty(password) || storedHash is null ||
            storedHash.Length != Prefix.Length + 22 + 1 + 43 ||
            !storedHash.StartsWith(Prefix, StringComparison.Ordinal))
            return false;

        var fields = storedHash[Prefix.Length..].Split('$');
        var salt = new byte[SaltLength];
        Span<byte> expected = stackalloc byte[KeyLength];
        if (fields.Length != 2 || !Decode(fields[0], salt) || !Decode(fields[1], expected))
            return false;

        var actual = DeriveKey(password, salt);
        try
        {
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(actual);
            CryptographicOperations.ZeroMemory(expected);
        }
    }

    public bool IsLegacyHash(string storedHash) => false;

    private static string Encode(ReadOnlySpan<byte> bytes) => Convert.ToBase64String(bytes).TrimEnd('=');

    private static bool Decode(string field, Span<byte> destination) =>
        Convert.TryFromBase64String(field.PadRight((field.Length + 3) / 4 * 4, '='), destination, out var length)
        && length == destination.Length && Encode(destination) == field;
}
