using System;
using System.IO;
using System.Security.Cryptography;
using MyAdminExplorer.Services;
using SentinelPath.Core;
using SentinelPath.Core.Security;
using Xunit;

namespace MyAdminExplorer.Tests;

public class PasswordUpgradeTests
{
    [Fact]
    public void NewPasswordUsesRandomSaltAndFixedArgon2idParameters()
    {
        var hasher = new CompositePasswordHasher();
        const string password = "Доступ 🔐";
        var hash = hasher.Hash(password);

        Assert.StartsWith("$argon2id$v=19$m=65536,t=3,p=4$", hash);
        Assert.NotEqual(hash, hasher.Hash(password));
        Assert.False(hasher.ShouldUpgrade(hash));
        Assert.True(hasher.Verify(password, hash));
        Assert.False(hasher.Verify(password + "!", hash));
        Assert.False(hasher.Verify(password, hash.Replace("65536", "99999")));
        Assert.False(hasher.Verify(password, hash[..^1] + "?"));
        Assert.False(hasher.Verify(password, hash[..^1]));
    }

    [Fact]
    public void LegacyHashesRemainReadableAndRequireUpgrade()
    {
        var hasher = new CompositePasswordHasher();
        (string Hash, string Password)[] legacy =
        {
            ("21232f297a57a5a743894a0e4a801fc3", "admin"),
            ("md5:21232f297a57a5a743894a0e4a801fc3", "admin"),
            ("pbkdf2:100000$AAECAwQFBgcICQoLDA0ODw==$ZoIlU5lQdTU/jo9wkEC6Kp+rY4k6gyf5rDGIchlhZWQ=", "пароль"),
            (new Pbkdf2PasswordHasher().Hash("admin"), "admin")
        };
        foreach (var (hash, password) in legacy)
        {
            Assert.True(hasher.ShouldUpgrade(hash));
            Assert.True(hasher.Verify(password, hash));
            Assert.False(hasher.Verify("wrong", hash));
        }
    }

    private sealed class SystemKeyStoreFactAttribute : FactAttribute
    {
        public SystemKeyStoreFactAttribute()
        {
            if (!OperatingSystem.IsWindows() &&
                !(OperatingSystem.IsLinux() && Environment.GetEnvironmentVariable("SENTINEL_TEST_KEYRING") == "1"))
                Skip = "Requires Windows DPAPI or a disposable Linux keyring with SENTINEL_TEST_KEYRING=1.";
        }
    }

    [SystemKeyStoreFact]
    public void SharedProfileReopensWithSystemKeyAfterSignOut()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(directory.FullName, "profile.db");
            DesktopSession Open() => new(path, new ProfileKeys(path, directory.FullName));
            var first = Open();
            var password = Guid.NewGuid().ToString();
            first.SignIn("owner", password, true);
            var backup = first.CreateBackup();
            first.SignOut();
            var second = Open();
            second.SignIn("owner", password);
            Assert.Equal(backup, Assert.Single(second.Backups()));
            second.SignOut();
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [SystemKeyStoreFact]
    public void SystemKeyStorePersistsOnlyOneKeyPerProfile()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(directory.FullName, "profile.db");
            var store = new ProfileKeys(path, directory.FullName);
            var key = RandomNumberGenerator.GetBytes(160);
            Assert.Null(store.Read());
            store.Create(key);
            Assert.Throws<IOException>(() => store.Create(RandomNumberGenerator.GetBytes(160)));
            Assert.Equal(key, new ProfileKeys(path, directory.FullName).Read());

            if (OperatingSystem.IsWindows())
            {
                var file = Assert.Single(directory.GetFiles("*.dpapi"));
                Assert.Equal(-1, File.ReadAllBytes(file.FullName).AsSpan().IndexOf(key));
                Assert.Equal(key, new ProfileKeys(path.ToUpperInvariant(), directory.FullName).Read());
                var other = new ProfileKeys(path + ".other", directory.FullName);
                other.Create(key);
                var second = Assert.Single(directory.GetFiles("*.dpapi"), item => item.Name != file.Name);
                File.Copy(file.FullName, second.FullName, overwrite: true);
                Assert.Throws<InvalidDataException>(() => other.Read());
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
