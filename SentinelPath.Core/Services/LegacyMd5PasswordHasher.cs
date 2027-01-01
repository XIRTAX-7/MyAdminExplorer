using System.Security.Cryptography;
using System.Text;

namespace MyAdminExplorer.Services;

// Только для переноса старых записей. Новые пароли сохраняет CompositePasswordHasher.
public class LegacyMd5PasswordHasher : IPasswordHasher
{
    public const string Prefix = "md5:";

    public string Hash(string password) =>
        Prefix + Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(password)));

    public bool Verify(string password, string storedHash)
    {
        if (password is null || !IsLegacyHash(storedHash))
        {
            return false;
        }

        var expected = Convert.FromHexString(WithoutPrefix(storedHash));
        return CryptographicOperations.FixedTimeEquals(MD5.HashData(Encoding.UTF8.GetBytes(password)), expected);
    }

    public bool IsLegacyHash(string storedHash) =>
        storedHash is not null && WithoutPrefix(storedHash) is { Length: 32 } value && value.All(Uri.IsHexDigit);

    private static string WithoutPrefix(string hash) =>
        hash.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) ? hash[Prefix.Length..] : hash;

    public static string ComputeMd5Hex(MD5 md5, string input) =>
        Convert.ToHexStringLower(md5.ComputeHash(Encoding.UTF8.GetBytes(input)));
}
