using System;
using System.IO;
using FluentAssertions;
using MyAdminExplorer.Services;
using Xunit;

namespace MyAdminExplorer.Tests;

public class AuthServiceTests : IDisposable
{
    private const string Md5 = "21232f297a57a5a743894a0e4a801fc3";
    private const string LegacyPbkdf2 = "pbkdf2:100000$AAECAwQFBgcICQoLDA0ODw==$ZoIlU5lQdTU/jo9wkEC6Kp+rY4k6gyf5rDGIchlhZWQ=";
    private readonly string _file = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
    private readonly FileUserRepository _repository;
    private readonly AuthService _auth;

    public AuthServiceTests()
    {
        _repository = new FileUserRepository(_file);
        _auth = new AuthService(_repository, new AccessPolicyService(), new CompositePasswordHasher(), new TestClock());
    }

    public void Dispose() => File.Delete(_file);

    [Fact]
    public void Authenticate_ReturnsFailure_ForUnknownUser()
    {
        var result = _auth.Authenticate("missing", "password");
        result.Success.Should().BeFalse();
        result.AccessResult.Should().Be(AccessResult.DeniedWrongPassword);
    }

    [Theory]
    [InlineData(Md5, "admin")]
    [InlineData("md5:" + Md5, "admin")]
    // Вектор получен старым конструктором Rfc2898DeriveBytes(string, byte[], int) с солью 00..0F.
    [InlineData(LegacyPbkdf2, "пароль")]
    public void Authenticate_UpgradesLegacyHashesAndPreservesPolicy(string oldHash, string password)
    {
        WriteUser(oldHash, true);

        var result = _auth.Authenticate("DEMO", password);

        result.Success.Should().BeTrue();
        var saved = _repository.FindByLogin("demo");
        saved.Password.Should().StartWith("pbkdf2:sha256$600000$");
        saved.Password.Should().Be(result.User.Password);
        saved.ForbiddenList.Should().Equal("Архив", "Windows");
        saved.EveryDay.Should().BeFalse();
        saved.From.Should().Be(new DateTime(2024, 6, 1));
        _auth.Authenticate("demo", password).Success.Should().BeTrue();
        _repository.FindByLogin("demo").Password.Should().Be(saved.Password);
    }

    [Theory]
    [InlineData("admin", false, AccessResult.DeniedEvenDay)]
    [InlineData("wrong", true, AccessResult.DeniedWrongPassword)]
    public void Authenticate_DoesNotRewriteFileWhenDenied(string password, bool even, AccessResult expected)
    {
        WriteUser(Md5, even);
        var original = File.ReadAllBytes(_file);

        var result = _auth.Authenticate("demo", password);

        result.Success.Should().BeFalse();
        result.AccessResult.Should().Be(expected);
        result.User.Should().BeNull();
        File.ReadAllBytes(_file).Should().Equal(original);
    }

    private void WriteUser(string passwordHash, bool even) =>
        File.WriteAllText(_file, $"demo|{passwordHash}|0|{even}|06/01/2024 00:00:00|06/30/2024 00:00:00|0|24|Архив?Windows");

    private sealed class TestClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2024, 6, 2, 12, 0, 0, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
