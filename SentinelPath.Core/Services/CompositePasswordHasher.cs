namespace MyAdminExplorer.Services;

public class CompositePasswordHasher : IPasswordHasher
{
    private readonly LegacyMd5PasswordHasher _legacyHasher = new();
    private readonly Pbkdf2PasswordHasher _modernHasher = new();

    public string Hash(string password) => _modernHasher.Hash(password);

    public bool Verify(string password, string storedHash) =>
        _modernHasher.Verify(password, storedHash) || _legacyHasher.Verify(password, storedHash);

    public bool IsLegacyHash(string storedHash) =>
        _legacyHasher.IsLegacyHash(storedHash) || _modernHasher.IsLegacyHash(storedHash);

    public bool ShouldUpgrade(string storedHash) => IsLegacyHash(storedHash);
}
