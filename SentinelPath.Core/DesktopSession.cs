using System.Security.Cryptography;
using MyAdminExplorer.Infrastructure;
using MyAdminExplorer.Models;
using MyAdminExplorer.Services;
using SentinelPath.Core.Security;
using SentinelPath.Core.Storage;

namespace SentinelPath.Core;

public sealed partial class DesktopSession
{
    private readonly string _file;
    private readonly string _legacy;
    private readonly IProfileKeys _keys;
    private readonly CompositePasswordHasher _hasher = new();
    private readonly AccessPolicyService _policy = new();
    private volatile User _current;
    private ECDsa _signer;
    private byte[] _secret;
    private byte[] _key;
    private ProfileStore Store => new(_file, _key);

    public DesktopSession() : this(AppPaths.DatabasePath) { }

    public DesktopSession(string file) : this(file, new ProfileKeys(file)) { }

    internal DesktopSession(string file, IProfileKeys keys)
    {
        _file = Path.GetFullPath(file);
        _legacy = Path.Combine(Path.GetDirectoryName(_file)!, "users.txt");
        _keys = keys;
    }

    public bool NeedsSetup => !File.Exists(_file) && !File.Exists(_legacy);
    public bool NeedsMigration => !File.Exists(_file) && File.Exists(_legacy);
    public string MigrationWarning { get; private set; } = "";
    public string Login => _current?.Login ?? "";
    public bool IsAdmin => _current?.Role == 1;

    public void SignIn(string login, string password, bool setup = false)
    {
        SignOut();
        using var lease = AcquireWriter();
        if (setup != NeedsSetup)
            throw new InvalidOperationException("Профиль изменился. Перезапустите приложение.");

        try
        {
            _secret = _keys.Read();
            if (_secret == null)
            {
                if (File.Exists(_file))
                    throw new InvalidDataException("Нет системного ключа существующего профиля.");
                Initialize(login, password, setup);
                return;
            }

            _key = ProfileSeal.DatabaseKey(_secret);
            if (!File.Exists(_file))
                RecoverPending();
            var users = Verified(Store);
            var user = Find(users, login);
            var result = new AuthService(_policy, _hasher).Authenticate(user, password);
            if (!result.Success)
            {
                Store.Log(new(DateTimeOffset.UtcNow, user?.Login ?? "—", "Отказ во входе", ""));
                throw new UnauthorizedAccessException(result.ErrorMessage);
            }
            if (user.Role == 1)
                _signer = ProfileSeal.Unlock(user, password, _secret);
            var entry = new AuditEntry(DateTimeOffset.UtcNow, user.Login, "Вход", "");
            if (_hasher.ShouldUpgrade(user.Password))
            {
                user.Password = _hasher.Hash(password);
                if (user.Role == 1) ProfileSeal.Sign(users, _signer);
                Store.SaveAll(users, entry);
            }
            else Store.Log(entry);
            _current = user;
            WarnIfLegacyRemains();
        }
        catch
        {
            SignOut();
            throw;
        }
    }

    private readonly Lock _sessionLock = new();

    public void SignOut()
    {
        lock (_sessionLock) ClearSession();
    }

    private void ClearSession()
    {
        _current = null;
        _signer?.Dispose();
        _signer = null;
        CryptographicOperations.ZeroMemory(_key);
        CryptographicOperations.ZeroMemory(_secret);
        _secret = _key = null;
        MigrationWarning = "";
    }

    public void ChangePassword(string current, string password)
    {
        using var lease = AcquireWriter();
        var users = ActiveUsers(_current, out var user);
        if (!_hasher.Verify(current, user.Password))
            throw new UnauthorizedAccessException("Текущий пароль неверен.");
        user.Password = Hash(password);
        if (user.Role == 1)
        {
            user.AdminEnvelope = ProfileSeal.Protect(_signer, password);
            ProfileSeal.Sign(users, _signer);
        }
        Store.SaveAll(users, Event("Смена пароля", user.Login));
        _current = user;
    }

    public IReadOnlyList<Account> Users() => AdminUsers().Select(Account.FromUser).ToArray();

    public void Save(Account account, string password, bool create)
    {
        using var lease = AcquireWriter();
        var users = AdminUsers();
        var index = FindOther(users, account.Login);
        if (create && index >= 0)
            throw new ArgumentException("Логин уже занят.");
        if (!create && index < 0)
            throw new ArgumentException("Пользователь уже удалён. Обновите список.");

        var keepPassword = !create && string.IsNullOrEmpty(password);
        if (account.IsAdmin && keepPassword && users[index].Role != 1)
            throw new ArgumentException("Для назначения администратора задайте новый пароль.");
        var user = account.ToUser(keepPassword ? users[index].Password : Hash(password));
        if (account.IsAdmin)
            user.AdminEnvelope = keepPassword ? users[index].AdminEnvelope : ProfileSeal.Protect(_signer, password);
        if (create) users.Add(user);
        else users[index] = user;
        ProfileSeal.Sign(users, _signer);
        Store.SaveAll(users, Event(create ? "Создание пользователя" : "Изменение пользователя", user.Login));
    }

    public void Delete(string login)
    {
        using var lease = AcquireWriter();
        var users = AdminUsers();
        var index = FindOther(users, login);
        if (index < 0)
            throw new ArgumentException("Пользователь не найден.");
        users.RemoveAt(index);
        ProfileSeal.Sign(users, _signer);
        Store.SaveAll(users, Event("Удаление пользователя", login));
    }

    public Task<IReadOnlyList<Entry>> BrowseAsync(string path, CancellationToken cancellationToken = default)
    {
        var session = _current;
        return Task.Run(() =>
        {
            User user;
            lock (_sessionLock) ActiveUsers(session, out user);
            var entries = DirectoryBrowser.List(path, user.Role == 1 ? [] : user.ForbiddenList, cancellationToken);
            if (_current != session)
                throw new UnauthorizedAccessException("Сеанс завершён.");
            return entries;
        }, cancellationToken);
    }

    private List<User> AdminUsers()
    {
        var users = ActiveUsers(_current, out var user);
        if (user.Role != 1 || _signer == null)
            throw new UnauthorizedAccessException("Требуются права администратора.");
        return users;
    }

    private List<User> ActiveUsers(User session, out User user)
    {
        if (session == null) throw new UnauthorizedAccessException("Войдите в профиль.");
        var users = Verified(Store);
        user = Find(users, session.Login);
        if (user == null || session != _current || user.Password != session.Password || user.Role != session.Role ||
            _policy.Evaluate(user, TimeProvider.System.GetLocalNow().DateTime) != AccessResult.Allowed)
            throw new UnauthorizedAccessException("Доступ к сеансу закрыт. Войдите заново.");
        return users;
    }

    private List<User> Verified(ProfileStore store)
    {
        var users = store.LoadAll().ToList();
        ProfileSeal.Verify(users, _secret);
        return users;
    }

    private static User Find(IEnumerable<User> users, string login) =>
        users.FirstOrDefault(u => string.Equals(u.Login, login, StringComparison.OrdinalIgnoreCase));

    private AuditEntry Event(string action, string target) => new(DateTimeOffset.UtcNow, Login, action, target);

    private int FindOther(List<User> users, string login)
    {
        if (string.Equals(login, Login, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Свой пароль можно изменить в настройках профиля.");
        return users.FindIndex(u => string.Equals(u.Login, login, StringComparison.OrdinalIgnoreCase));
    }

    private string Hash(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            throw new ArgumentException("Пароль должен содержать не менее 8 символов.");
        return _hasher.Hash(password);
    }

    private FileStream AcquireWriter()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
        try
        {
            return new FileStream(_file + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException ex)
        {
            throw new IOException("Не удалось заблокировать профиль для записи. Повторите позже.", ex);
        }
    }
}
