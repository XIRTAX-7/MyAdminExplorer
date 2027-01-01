using System;
using MyAdminExplorer.Models;
using FluentAssertions;
using MyAdminExplorer.Services;
using Xunit;

namespace MyAdminExplorer.Tests;

public class AuthServiceTests
{
    private const string Md5 = "21232f297a57a5a743894a0e4a801fc3";
    private const string LegacyPbkdf2 = "pbkdf2:100000$AAECAwQFBgcICQoLDA0ODw==$ZoIlU5lQdTU/jo9wkEC6Kp+rY4k6gyf5rDGIchlhZWQ=";
    private readonly AuthService _auth = new(new AccessPolicyService(), new CompositePasswordHasher(), new TestClock());

    [Fact]
    public void Authenticate_ReturnsSameErrorForUnknownUserAndWrongPassword()
    {
        var result = _auth.Authenticate(null, "password");
        result.Success.Should().BeFalse();
        result.AccessResult.Should().Be(AccessResult.DeniedWrongPassword);
        result.ErrorMessage.Should().Be(_auth.Authenticate(CreateUser(Md5), "wrong").ErrorMessage);
    }

    [Theory]
    [InlineData(Md5, "admin")]
    [InlineData("md5:" + Md5, "admin")]
    [InlineData(LegacyPbkdf2, "пароль")]
    public void Authenticate_VerifiesLegacyHashesWithoutModifyingAccount(string hash, string password)
    {
        var user = CreateUser(hash);

        var result = _auth.Authenticate(user, password);

        result.Success.Should().BeTrue();
        result.User.Should().BeSameAs(user);
        user.Password.Should().Be(hash);
        user.ForbiddenList.Should().Equal("Архив", "Windows");
    }

    [Fact]
    public void Authenticate_AcceptsCurrentHash()
    {
        var user = CreateUser(new CompositePasswordHasher().Hash("пароль"));
        _auth.Authenticate(user, "пароль").Success.Should().BeTrue();
    }

    [Theory]
    [InlineData("admin", AccessResult.DeniedEvenDay)]
    [InlineData("wrong", AccessResult.DeniedWrongPassword)]
    [InlineData("", AccessResult.DeniedWrongPassword)]
    [InlineData(null, AccessResult.DeniedWrongPassword)]
    public void Authenticate_ChecksPasswordBeforeAccessPolicy(string password, AccessResult expected)
    {
        var user = CreateUser(Md5);
        user.Even = false;

        var result = _auth.Authenticate(user, password);

        result.Success.Should().BeFalse();
        result.AccessResult.Should().Be(expected);
        result.User.Should().BeNull();
        user.Password.Should().Be(Md5);
    }

    private static User CreateUser(string hash) => new()
    {
        Login = "demo",
        Password = hash,
        Even = true,
        From = new DateTime(2024, 6, 1),
        To = new DateTime(2024, 6, 30),
        ToTime = 24,
        ForbiddenList = ["Архив", "Windows"]
    };

    private sealed class TestClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2024, 6, 2, 12, 0, 0, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
