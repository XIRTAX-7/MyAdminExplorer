using System;
using System.IO;
using System.Linq;
using System.Text;
using MyAdminExplorer.Services;
using SentinelPath.Core;
using SentinelPath.Core.Security;
using SentinelPath.Core.Storage;
using Xunit;

namespace MyAdminExplorer.Tests;

public sealed class EncryptedProfileTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("sentinel-db-");
    private readonly TestProfileKeys _keys = new();
    private string Database => Path.Combine(_root.FullName, "profile.db");
    private string Legacy => Path.Combine(_root.FullName, "users.txt");
    private DesktopSession Session() => new(Database, _keys);
    private ProfileStore Store => new(Database, ProfileSeal.DatabaseKey(_keys.Read()));
    private static Account Guest => new("guest", false, DateTime.Today.AddDays(-1), DateTime.Today.AddDays(1), 0, 24, 0, ["private"]);
    private const string Password = "example password";

    [Fact]
    public void MigrationAuthenticatesOwnerAndUpgradesHashesOnlyOnSuccessfulLogin()
    {
        var hash = new Pbkdf2PasswordHasher().Hash(Password);
        var source = $"owner|{hash}|1|False|2000-01-01|2099-01-01|0|24||True\n" +
            $"other|{hash}|1|False|2000-01-01|2099-01-01|0|24||True\n" +
            "guest|21232f297a57a5a743894a0e4a801fc3|0|False|2000-01-01|2099-01-01|0|24|Закрыто|True";
        File.WriteAllText(Legacy, source);
        var session = Session();
        Assert.True(session.NeedsMigration);
        Assert.False(session.NeedsSetup);
        Assert.Throws<UnauthorizedAccessException>(() => session.SignIn("guest", "admin"));
        Assert.Throws<UnauthorizedAccessException>(() => session.SignIn("owner", "wrong"));
        Assert.Equal(source, File.ReadAllText(Legacy));
        Assert.False(File.Exists(Database));
        session.SignIn("owner", Password);
        Assert.False(File.Exists(Legacy));
        Assert.Single(session.Backups());
        Assert.Equal("owner", Assert.Single(session.Users(), u => u.IsAdmin).Login);
        Assert.StartsWith("$argon2id$", Store.LoadAll().Single(u => u.Login == "owner").Password);
        Assert.Equal("Закрыто", session.Users().Single(u => u.Login == "guest").Forbidden.Single());
        File.WriteAllText(Legacy, source);
        session.SignIn("other", Password);
        Assert.False(session.IsAdmin);
        session.SignIn("guest", "admin");
        Assert.StartsWith("$argon2id$", Store.LoadAll().Single(u => u.Login == "guest").Password);
        Assert.Throws<UnauthorizedAccessException>(() => session.CreateBackup());
        Assert.Throws<UnauthorizedAccessException>(() => session.Audit());
    }

    [Fact]
    public void ModifiedRightsAreRejectedEvenInsideAnEncryptedDatabase()
    {
        var session = Session();
        session.SignIn("owner", Password, true);
        session.Save(Guest, Password, true);
        var users = Store.LoadAll();
        var guest = users.Single(u => u.Login == "guest");
        guest.Role = 1;
        guest.AdminEnvelope = users.Single(u => u.Login == "owner").AdminEnvelope;
        Store.SaveAll(users, new(DateTimeOffset.UtcNow, "test", "test", ""));
        Assert.Throws<InvalidDataException>(() => session.Users());
        Assert.Throws<InvalidDataException>(() => Session().SignIn("guest", Password));
        guest.Role = 0;
        guest.AdminEnvelope = "";
        guest.ForbiddenList.Clear();
        Store.SaveAll(users, new(DateTimeOffset.UtcNow, "test", "test", ""));
        Assert.Throws<InvalidDataException>(() => session.Users());
    }

    [Fact]
    public void BackupRequiresPasswordAndPreservesPreviousState()
    {
        var session = Session();
        session.SignIn("owner", Password, true);
        var name = session.CreateBackup();
        foreach (var file in new[] { Database, Path.Combine(_root.FullName, "backups", name) })
        {
            var bytes = File.ReadAllBytes(file);
            Assert.False(bytes.AsSpan().StartsWith("SQLite format 3"u8));
            Assert.DoesNotContain("owner", Encoding.UTF8.GetString(bytes));
            Assert.Throws<InvalidDataException>(() => new ProfileStore(file, new byte[32]).LoadAll());
        }
        session.Save(Guest, Password, true);
        Assert.Throws<UnauthorizedAccessException>(() => session.RestoreBackup(name, "wrong"));
        Assert.Throws<ArgumentException>(() => session.RestoreBackup("../profile.db", Password));
        session.RestoreBackup(name, Password);
        Assert.False(session.IsAdmin);
        session.SignIn("owner", Password);
        Assert.Single(session.Users());
        Assert.Equal(2, session.Backups().Count);
        Assert.Contains(session.Audit(), e => e.Action == "Восстановление");
        Assert.DoesNotContain(session.Audit(), e => e.ToString().Contains(Password));
    }

    [Fact]
    public void CorruptBackupCannotReplaceLiveProfile()
    {
        var session = Session();
        session.SignIn("owner", Password, true);
        var name = session.CreateBackup();
        var path = Path.Combine(_root.FullName, "backups", name);
        using (var file = File.OpenWrite(path)) file.SetLength(file.Length / 2);
        session.Save(Guest, Password, true);
        Assert.Throws<InvalidDataException>(() => session.RestoreBackup(name, Password));
        Assert.Equal(2, session.Users().Count);
    }

    [Fact]
    public void InterruptedPublicationRecoversAndMissingKeysNeverResetProfile()
    {
        var session = Session();
        session.SignIn("owner", Password, true);
        session.SignOut();
        File.Move(Database, Database + ".pending");
        session.SignIn("owner", Password, true);
        Assert.True(session.IsAdmin);
        Assert.Throws<InvalidDataException>(() => new DesktopSession(Database, new TestProfileKeys()).SignIn("owner", Password));
        File.Move(Database, Database + ".off");
        Assert.Throws<InvalidDataException>(() => Session().SignIn("new", Password, true));
    }

    [Fact]
    public void PromotionRequiresNewPasswordAndDemotionRevokesLiveSession()
    {
        var owner = Session();
        owner.SignIn("owner", Password, true);
        owner.Save(Guest, Password, true);
        var promoted = Guest with { IsAdmin = true };
        Assert.Throws<ArgumentException>(() => owner.Save(promoted, "", false));
        owner.Save(promoted, "second password", false);
        var other = Session();
        other.SignIn("guest", "second password");
        other.ChangePassword("second password", "third password");
        other.SignIn("guest", "third password");
        Assert.Equal(2, other.Users().Count);
        owner.Save(Guest, "", false);
        Assert.Throws<UnauthorizedAccessException>(() => other.Users());
    }

    public void Dispose() => _root.Delete(true);
}
