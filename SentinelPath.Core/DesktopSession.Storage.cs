using System.Security.Cryptography;
using MyAdminExplorer.Models;
using MyAdminExplorer.Services;
using SentinelPath.Core.Security;
using SentinelPath.Core.Storage;

namespace SentinelPath.Core;

public sealed partial class DesktopSession
{
    private string Pending => _file + ".pending";
    private string BackupDirectory => Path.Combine(Path.GetDirectoryName(_file)!, "backups");

    private void Initialize(string login, string password, bool setup)
    {
        List<User> users;
        User owner;
        byte[] original = null;
        if (setup)
        {
            owner = new Account(login, true, new DateTime(2000, 1, 1),
                new DateTime(9999, 12, 30), 0, 24, 0, []).ToUser(Hash(password));
            users = [owner];
        }
        else
        {
            original = Digest(_legacy);
            users = new FileUserRepository(_legacy).LoadAll().ToList();
            owner = Find(users, login);
            if (owner?.Role != 1 || string.IsNullOrEmpty(password) || !_hasher.Verify(password, owner.Password))
                throw new UnauthorizedAccessException("Для переноса нужен логин и пароль администратора users.txt.");
            foreach (var user in users)
                if (user != owner) user.Role = 0;
            owner.Password = _hasher.Hash(password);
        }

        _signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        _secret = ProfileSeal.Create(_signer);
        _key = ProfileSeal.DatabaseKey(_secret);
        owner.AdminEnvelope = ProfileSeal.Protect(_signer, password);
        ProfileSeal.Sign(users, _signer);

        // Сначала проверяем файл, затем регистрируем ключ. После регистрации
        // даже при сбое питания можно завершить перенос через RecoverPending.
        if (File.Exists(Pending))
            File.Move(Pending, Pending + "." + Guid.NewGuid().ToString("N") + ".orphan");
        var staged = new ProfileStore(Pending, _key);
        staged.Initialize(users, new(DateTimeOffset.UtcNow, owner.Login,
            setup ? "Создание профиля" : "Перенос профиля", ""));
        try
        {
            Verified(staged);
            if (!setup)
            {
                Copy(staged);
                if (!Digest(_legacy).SequenceEqual(original))
                    throw new IOException("users.txt изменился во время переноса.");
            }
        }
        catch
        {
            File.Delete(Pending);
            throw;
        }

        _keys.Create(_secret);
        using (var check = new SecretCheck(_keys.Read()))
            if (!check.Matches(_secret))
                throw new InvalidDataException("Не удалось проверить системный ключ.");
        File.Move(Pending, _file);
        Verified(Store);
        if (!setup)
        {
            try
            {
                if (Digest(_legacy).SequenceEqual(original)) File.Delete(_legacy);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        _current = owner;
        WarnIfLegacyRemains();
    }

    private sealed class SecretCheck(byte[] value) : IDisposable
    {
        public bool Matches(byte[] expected) => CryptographicOperations.FixedTimeEquals(value, expected);
        public void Dispose() => CryptographicOperations.ZeroMemory(value);
    }

    private static byte[] Digest(string file)
    {
        using var stream = File.OpenRead(file);
        return SHA256.HashData(stream);
    }

    private void RecoverPending()
    {
        if (!File.Exists(Pending))
            throw new InvalidDataException("Ключ уже существует. Восстановите profile.db из резервной копии.");
        Verified(new ProfileStore(Pending, _key));
        File.Move(Pending, _file);
    }

    private void WarnIfLegacyRemains()
    {
        if (File.Exists(_legacy))
            MigrationWarning = "На диске остался незашифрованный users.txt. Уберите его в защищённое хранилище.";
    }

    public IReadOnlyList<AuditEntry> Audit()
    {
        AdminUsers();
        return Store.Audit();
    }

    public IReadOnlyList<string> Backups()
    {
        AdminUsers();
        if (!Directory.Exists(BackupDirectory)) return [];
        return new DirectoryInfo(BackupDirectory).EnumerateFiles("*.db")
            .Where(file => !file.Attributes.HasFlag(FileAttributes.ReparsePoint))
            .Select(file => file.Name).OrderDescending(StringComparer.Ordinal).ToArray();
    }

    public string CreateBackup()
    {
        using var lease = AcquireWriter();
        AdminUsers();
        var name = Copy(Store);
        Store.Log(Event("Создание копии", name));
        return name;
    }

    private string Copy(ProfileStore source)
    {
        Directory.CreateDirectory(BackupDirectory);
        var name = FormattableString.Invariant($"{DateTime.Now:yyyy-MM-dd_HH-mm-ss_fff}-{Guid.NewGuid().ToString("N")[..8]}.db");
        var path = Path.Combine(BackupDirectory, name);
        source.Backup(path);
        var backup = new ProfileStore(path, _key);
        backup.CheckIntegrity();
        Verified(backup);
        return name;
    }

    public void RestoreBackup(string name, string currentPassword)
    {
        using var lease = AcquireWriter();
        AdminUsers();
        if (!_hasher.Verify(currentPassword, _current.Password))
            throw new UnauthorizedAccessException("Текущий пароль неверен.");
        if (!Backups().Contains(name, StringComparer.Ordinal))
            throw new ArgumentException("Выберите существующую резервную копию.");

        var temporary = _file + "." + Path.GetRandomFileName();
        File.Copy(Path.Combine(BackupDirectory, name), temporary);
        try
        {
            var staged = new ProfileStore(temporary, _key);
            staged.CheckIntegrity();
            Verified(staged);
            staged.Log(Event("Восстановление", name));
            Copy(Store);
            File.Move(temporary, _file, overwrite: true);
            SignOut();
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
