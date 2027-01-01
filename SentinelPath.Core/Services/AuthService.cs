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

public sealed class AuthService(AccessPolicyService policy, CompositePasswordHasher hasher, TimeProvider clock = null)
{
    private const string InvalidCredentials = "Неверный логин или пароль.";
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    public AuthResult Authenticate(User user, string password)
    {
        if (user == null || string.IsNullOrWhiteSpace(user.Login) ||
            string.IsNullOrEmpty(password) || !hasher.Verify(password, user.Password))
        {
            return AuthResult.Failed(InvalidCredentials);
        }

        var access = policy.Evaluate(user, _clock.GetLocalNow().DateTime);
        return access == AccessResult.Allowed
            ? AuthResult.Succeeded(user)
            : new AuthResult
            {
                AccessResult = access,
                ErrorMessage = policy.GetDeniedMessage(user, access)
            };
    }
}
