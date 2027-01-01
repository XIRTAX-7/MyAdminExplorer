using System.Security.Cryptography;
using System.Text;
using MyAdminExplorer.Models;
using MyAdminExplorer.Services;

namespace SentinelPath.Core.Security;

// Ключ базы открывает файл. Изменять подписанные права может только владелец
// закрытого ключа, который защищён паролем каждого администратора отдельно.
internal static class ProfileSeal
{
    private const int KeySize = 32;
    private const int SaltSize = 16;

    internal static byte[] Create(ECDsa signer) =>
        [.. RandomNumberGenerator.GetBytes(KeySize), .. signer.ExportSubjectPublicKeyInfo()];

    internal static byte[] DatabaseKey(byte[] secret) => secret[..KeySize];

    internal static string Protect(ECDsa signer, string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Argon2PasswordHasher.DeriveKey(password, salt);
        try
        {
            var data = signer.ExportEncryptedPkcs8PrivateKey(key,
                new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 100_000));
            return Convert.ToBase64String([.. salt, .. data]);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    internal static ECDsa Unlock(User administrator, string password, byte[] secret)
    {
        var data = Convert.FromBase64String(administrator.AdminEnvelope);
        if (data.Length <= SaltSize) throw InvalidProfile();
        var key = Argon2PasswordHasher.DeriveKey(password, data[..SaltSize]);
        var signer = ECDsa.Create();
        try
        {
            signer.ImportEncryptedPkcs8PrivateKey(key, data.AsSpan(SaltSize), out var read);
            if (read != data.Length - SaltSize ||
                !secret.AsSpan(KeySize).SequenceEqual(signer.ExportSubjectPublicKeyInfo()))
                throw InvalidProfile();
            return signer;
        }
        catch
        {
            signer.Dispose();
            throw;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    internal static void Sign(IReadOnlyList<User> users, ECDsa signer)
    {
        var signature = Convert.ToBase64String(signer.SignData(Manifest(users), HashAlgorithmName.SHA256));
        foreach (var user in users)
            user.Signature = signature;
    }

    internal static void Verify(IReadOnlyList<User> users, byte[] secret)
    {
        if (users.Count == 0 || !users.Any(u => u.Role == 1) ||
            users.Any(u => u.Role > 1 || (u.Role == 1) != !string.IsNullOrEmpty(u.AdminEnvelope) ||
                u.Signature != users[0].Signature) ||
            users.Select(u => u.Login).Distinct(StringComparer.OrdinalIgnoreCase).Count() != users.Count)
            throw InvalidProfile();

        try
        {
            using var verifier = ECDsa.Create();
            verifier.ImportSubjectPublicKeyInfo(secret.AsSpan(KeySize), out var read);
            if (read != secret.Length - KeySize ||
                !verifier.VerifyData(Manifest(users), Convert.FromBase64String(users[0].Signature), HashAlgorithmName.SHA256))
                throw InvalidProfile();
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException or ArgumentException)
        {
            throw InvalidProfile(ex);
        }
    }

    private static InvalidDataException InvalidProfile(Exception inner = null) =>
        new("Не удалось подтвердить права пользователей. Восстановите проверенную копию профиля.", inner);

    // Подписываем весь набор правил, чтобы перестановка, добавление или удаление записи
    // не проходили проверку. Пароль обычного пользователя он меняет сам.
    private static byte[] Manifest(IReadOnlyList<User> users)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        writer.Write("SentinelPath/Access/v1");
        writer.Write(users.Count);
        foreach (var user in users.OrderBy(u => u.Login, StringComparer.Ordinal))
        {
            writer.Write(user.Login);
            writer.Write(user.Role);
            writer.Write(user.Even);
            writer.Write(user.EveryDay);
            writer.Write(user.From.Date.Ticks);
            writer.Write(user.To.Date.Ticks);
            writer.Write(user.FromTime);
            writer.Write(user.ToTime);
            writer.Write(user.ForbiddenList.Count);
            foreach (var rule in user.ForbiddenList) writer.Write(rule);
            if (user.Role == 1)
            {
                writer.Write(user.Password);
                writer.Write(user.AdminEnvelope);
            }
        }
        writer.Flush();
        return stream.ToArray();
    }
}
