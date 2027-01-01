using MyAdminExplorer.Infrastructure;
using MyAdminExplorer.Models;
using MyAdminExplorer.Services;

namespace SentinelPath.Core;

public sealed class DesktopSession
{
    private readonly string _file;
    private readonly FileUserRepository _repository;
    private readonly CompositePasswordHasher _hasher = new();
    private readonly AccessPolicyService _policy = new();
    private readonly AuthService _auth;
    private volatile User _current;

    public DesktopSession() : this(AppPaths.UsersFilePath) { }

    public DesktopSession(string file)
    {
        _file = Path.GetFullPath(file);
        _repository = new FileUserRepository(_file);
        _auth = new AuthService(_repository, _policy, _hasher);
    }

    public bool NeedsSetup => !File.Exists(_file);
    public string Login => _current?.Login ?? "";
    public bool IsAdmin => _current?.Role == 1;

    public void SignIn(string login, string password, bool setup = false)
    {
        SignOut();
        using var lease = AcquireWriter();
        if (setup != NeedsSetup)
            throw new InvalidOperationException("Профиль изменился. Перезапустите приложение.");
        if (setup)
        {
            var admin = new Account(login, true, new DateTime(2000, 1, 1),
                new DateTime(9999, 12, 30), 0, 24, 0, []);
            var user = admin.ToUser(Hash(password));
            _repository.SaveAll([user]);
            _current = user;
            return;
        }

        var result = _auth.Authenticate(login, password);
        if (!result.Success)
            throw new UnauthorizedAccessException(result.ErrorMessage);
        _current = result.User;
    }

    public void SignOut() => _current = null;

    public void ChangePassword(string current, string password)
    {
        using var lease = AcquireWriter();
        var user = RequireUser(_current);
        if (!_hasher.Verify(current, user.Password))
            throw new UnauthorizedAccessException("Текущий пароль неверен.");
        user.Password = Hash(password);
        _repository.UpdatePassword(user.Login, user.Password, user.Role, user);
        _current = user;
    }

    public IReadOnlyList<Account> Users() =>
        AdminUsers().Select(Account.FromUser).ToArray();

    public void Save(Account account, string password, bool create)
    {
        using var lease = AcquireWriter();
        var users = AdminUsers();
        var index = FindOther(users, account.Login);
        if (create && index >= 0)
            throw new ArgumentException("Логин уже занят.");
        if (!create && index < 0)
            throw new ArgumentException("Пользователь уже удалён. Обновите список.");

        var hash = !create && string.IsNullOrEmpty(password) ? users[index].Password : Hash(password);
        var user = account.ToUser(hash);
        if (create)
            users.Add(user);
        else
            users[index] = user;
        _repository.SaveAll(users);
    }

    public void Delete(string login)
    {
        using var lease = AcquireWriter();
        var users = AdminUsers();
        var index = FindOther(users, login);
        if (index < 0)
            throw new ArgumentException("Пользователь не найден.");
        users.RemoveAt(index);
        _repository.SaveAll(users);
    }

    public Task<IReadOnlyList<Entry>> BrowseAsync(string path, CancellationToken cancellationToken = default)
    {
        var session = _current;
        return Task.Run(() =>
        {
            var user = RequireUser(session);
            var entries = DirectoryBrowser.List(path, user.Role == 1 ? [] : user.ForbiddenList, cancellationToken);
            if (_current != session)
                throw new UnauthorizedAccessException("Сеанс завершён.");
            return entries;
        }, cancellationToken);
    }

    private List<User> AdminUsers()
    {
        if (RequireUser(_current).Role != 1)
            throw new UnauthorizedAccessException("Требуются права администратора.");
        return _repository.LoadAll().ToList();
    }

    private User RequireUser(User session)
    {
        var user = session == null ? null : _repository.FindByLogin(session.Login);
        if (user == null || user.Password != session.Password || user.Role != session.Role ||
            _policy.Evaluate(user, TimeProvider.System.GetLocalNow().DateTime) != AccessResult.Allowed)
            throw new UnauthorizedAccessException("Доступ к сеансу закрыт. Войдите заново.");
        return user;
    }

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
