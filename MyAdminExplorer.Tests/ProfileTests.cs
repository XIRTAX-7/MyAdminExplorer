using System;
using System.IO;
using FluentAssertions;
using MyAdminExplorer.Infrastructure;
using MyAdminExplorer.Models;
using MyAdminExplorer.Services;
using Xunit;

namespace MyAdminExplorer.Tests;

public class ProfileTests : IDisposable
{
    private const string Original = "demo|hash|0|true|2024-01-01|2024-12-31|0|24|";
    private readonly string _file = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
    private readonly FileUserRepository _repository;

    public ProfileTests()
    {
        File.WriteAllText(_file, Original);
        _repository = new FileUserRepository(_file);
    }

    public void Dispose() => File.Delete(_file);

    [Fact]
    public void DefaultProfile_UsesPlatformDataDirectory()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.DoNotVerify);
        AppPaths.UsersFilePath.Should().Be(Path.Combine(local, "SentinelPath", "users.txt"));
    }

    [Fact]
    public void Repository_RoundTripsEveryDayAndIgnoresComments()
    {
        File.WriteAllText(_file, "# Комментарий\n\n" + Original);
        var user = _repository.FindByLogin("demo");
        user.EveryDay.Should().BeFalse();
        user.EveryDay = true;

        _repository.SaveAll([user]);

        _repository.FindByLogin("demo").EveryDay.Should().BeTrue();
        if (!OperatingSystem.IsWindows())
        {
            File.GetUnixFileMode(_file).Should().Be(UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }

    [Theory]
    [InlineData("DEMO")]
    [InlineData("bad|login")]
    [InlineData("bad\nlogin")]
    [InlineData("#comment")]
    public void SaveAll_KeepsPreviousFileIfSecondRecordIsInvalid(string login)
    {
        var user = _repository.FindByLogin("demo");
        user.EveryDay = true;
        var other = new User { Login = login, Password = "hash" };

        Assert.Throws<InvalidDataException>(() => _repository.SaveAll([user, other]));

        File.ReadAllText(_file).Should().Be(Original);
    }

    [Theory]
    [InlineData("")]
    [InlineData("# comment")]
    [InlineData(Original + "\nDEMO|hash|0|true|2024-01-01|2024-12-31|0|24|")]
    [InlineData(Original + "|not-a-bool")]
    [InlineData("demo|hash|999|false|2024-01-01|2024-12-31|0|24|")]
    [InlineData("demo|hash|0|false|2024-01-01|2024-12-31|0|25|")]
    public void LoadAll_RejectsInvalidProfile(string content)
    {
        File.WriteAllText(_file, content);

        Assert.Throws<InvalidDataException>(() => _repository.LoadAll());
    }

    [Fact]
    public void UpdatePassword_DoesNotRecreateDeletedAccount()
    {
        var user = _repository.FindByLogin("demo");
        File.Delete(_file);

        Assert.Throws<InvalidOperationException>(() => _repository.UpdatePassword("demo", "new", 0, user));

        File.Exists(_file).Should().BeFalse();
    }

    [Fact]
    public void Evaluate_AdminIgnoresExpiredWindowAndParity()
    {
        var user = new User { Role = 1, Even = false };
        new AccessPolicyService().Evaluate(user, new DateTime(2024, 6, 2)).Should().Be(AccessResult.Allowed);
    }

    [Fact]
    public void Evaluate_EveryDaySkipsParityButHonorsInclusiveBoundaries()
    {
        var user = _repository.FindByLogin("demo");
        user.EveryDay = true;
        user.FromTime = 9;
        user.ToTime = 18;
        var policy = new AccessPolicyService();

        policy.Evaluate(user, user.From.AddHours(9).AddTicks(-1)).Should().Be(AccessResult.DeniedNotYetActive);
        policy.Evaluate(user, user.From.AddHours(9)).Should().Be(AccessResult.Allowed);
        policy.Evaluate(user, user.From.AddDays(1).AddHours(23)).Should().Be(AccessResult.Allowed);
        policy.Evaluate(user, user.To.AddHours(18)).Should().Be(AccessResult.Allowed);
        policy.Evaluate(user, user.To.AddHours(18).AddTicks(1)).Should().Be(AccessResult.DeniedExpired);
    }

    [Theory]
    [InlineData("pbkdf2:sha256$0$invalid$invalid")]
    [InlineData("pbkdf2:100000$invalid$invalid")]
    [InlineData("pbkdf2:2147483647$AAECAwQFBgcICQoLDA0ODw==$ZoIlU5lQdTU/jo9wkEC6Kp+rY4k6gyf5rDGIchlhZWQ=")]
    [InlineData("pbkdf2:sha256$600000$AA==$AA==")]
    [InlineData("md5:ZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZ")]
    public void Verify_DeniesMalformedHashes(string hash)
    {
        new CompositePasswordHasher().Verify("пароль", hash).Should().BeFalse();
    }
}
