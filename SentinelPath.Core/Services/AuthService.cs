using MyAdminExplorer.Models;

namespace MyAdminExplorer.Services;

public class AuthResult
{
    public bool Success { get; set; }
    public User User { get; set; }
    public AccessResult AccessResult { get; set; }
    public string ErrorMessage { get; set; }

    public static AuthResult Failed(string message) =>
        new() { AccessResult = AccessResult.DeniedWrongPassword, ErrorMessage = message };

    public static AuthResult Succeeded(User user) =>
        new() { Success = true, User = user, AccessResult = AccessResult.Allowed };
}

public class AuthService
{
    private const string InvalidCredentials = "Неверный логин или пароль.";
    private readonly FileUserRepository _repository;
    private readonly AccessPolicyService _accessPolicy;
    private readonly CompositePasswordHasher _passwordHasher;
    private readonly TimeProvider _clock;

    public AuthService()
        : this(new FileUserRepository(), new AccessPolicyService(), new CompositePasswordHasher())
    {
    }

    public AuthService(FileUserRepository repository, AccessPolicyService accessPolicy,
        CompositePasswordHasher passwordHasher, TimeProvider clock = null)
    {
        _repository = repository;
        _accessPolicy = accessPolicy;
        _passwordHasher = passwordHasher;
        _clock = clock ?? TimeProvider.System;
    }

    public AuthResult Authenticate(string login, string password)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password))
        {
            return AuthResult.Failed(InvalidCredentials);
        }

        var user = _repository.FindByLogin(login);
        if (user == null || !_passwordHasher.Verify(password, user.Password))
        {
            return AuthResult.Failed(InvalidCredentials);
        }

        var access = _accessPolicy.Evaluate(user, _clock.GetLocalNow().DateTime);
        if (access != AccessResult.Allowed)
        {
            return new AuthResult
            {
                AccessResult = access,
                ErrorMessage = _accessPolicy.GetDeniedMessage(user, access)
            };
        }

        if (_passwordHasher.ShouldUpgrade(user.Password))
        {
            ChangePassword(user, password);
        }

        return AuthResult.Succeeded(user);
    }

    public void ChangePassword(User user, string newPassword)
    {
        var hash = HashPassword(newPassword);
        _repository.UpdatePassword(user.Login, hash, user.Role, user);
        user.Password = hash;
    }

    public string HashPassword(string password) => _passwordHasher.Hash(password);
}
