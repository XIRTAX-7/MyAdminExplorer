namespace MyAdminExplorer.Services;

public class CompositePasswordHasher : IPasswordHasher
{
    private readonly LegacyMd5PasswordHasher _md5 = new();
    private readonly Pbkdf2PasswordHasher _pbkdf2 = new();
    private readonly Argon2PasswordHasher _argon2 = new();

    public string Hash(string password) => _argon2.Hash(password);

    public bool Verify(string password, string storedHash) =>
        _argon2.Verify(password, storedHash) || _pbkdf2.Verify(password, storedHash) || _md5.Verify(password, storedHash);

    public bool IsLegacyHash(string storedHash) =>
        _md5.IsLegacyHash(storedHash) ||
        storedHash?.StartsWith(Pbkdf2PasswordHasher.Prefix, StringComparison.OrdinalIgnoreCase) == true;

    public bool ShouldUpgrade(string storedHash) => IsLegacyHash(storedHash);
}
