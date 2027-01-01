using System;
using System.IO;
using System.Threading.Tasks;
using SentinelPath.Core;
using Xunit;

namespace MyAdminExplorer.Tests;

public sealed class DesktopSessionTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("sentinel-test-");
    private readonly TestProfileKeys _keys = new();
    private DesktopSession Session() => new(Path.Combine(_root.FullName, "data", "profile.db"), _keys);
    private static Account Reader(params string[] denied) =>
        new("reader", false, DateTime.Today.AddDays(-2), DateTime.Today.AddDays(2), 0, 24, 0, denied);

    [Fact]
    public async Task SetupAndRoleChangesAreCheckedAcrossClients()
    {
        var admin = Session();
        var client = Session();
        Assert.True(admin.NeedsSetup);
        Assert.Throws<InvalidOperationException>(() => admin.SignIn("owner", "password A"));
        Assert.Throws<ArgumentException>(() => admin.SignIn("owner", "short", true));
        admin.SignIn("owner", "password A", true);
        Assert.False(client.NeedsSetup);
        Assert.Throws<InvalidOperationException>(() => client.SignIn("owner", "password A", true));
        Assert.Throws<ArgumentException>(() => admin.Delete("OWNER"));
        admin.Save(Reader(), "password B", true);
        Assert.Throws<ArgumentException>(() => admin.Save(Reader(), "password C", true));
        client.SignIn("READER", "password B");
        Assert.Throws<UnauthorizedAccessException>(() => client.Users());
        Assert.Throws<UnauthorizedAccessException>(() => client.Delete("owner"));
        Assert.Throws<UnauthorizedAccessException>(() => client.Save(Reader() with { IsAdmin = true }, "", false));
        client.ChangePassword("password B", "password D");
        client.SignOut();
        Assert.Throws<UnauthorizedAccessException>(() => client.SignIn("reader", "password B"));
        client.SignIn("reader", "password D");
        admin.Delete("reader");
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => client.BrowseAsync(""));
    }

    [Fact]
    public async Task RestrictionsApplyBeforeListingAndOnEveryNavigation()
    {
        var admin = Session();
        admin.SignIn("owner", "password A", true);
        var child = _root.CreateSubdirectory("private/sub");
        var sibling = _root.CreateSubdirectory("private2");
        File.WriteAllText(Path.Combine(sibling.FullName, "private"), "abc");
        admin.Save(Reader("private"), "password B", true);
        var client = Session();
        client.SignIn("reader", "password B");
        Assert.DoesNotContain(await client.BrowseAsync(_root.FullName), e => e.Name == "private");
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => client.BrowseAsync(child.FullName));
        Assert.Equal(3L, Assert.Single(await client.BrowseAsync(sibling.FullName)).Size);
        admin.Save(Reader(sibling.FullName), "", false);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => client.BrowseAsync(sibling.FullName));
        Assert.Empty(await client.BrowseAsync(child.FullName));
        Assert.Throws<ArgumentException>(() => admin.Save(Reader("bad|rule"), "", false));
        if (!OperatingSystem.IsWindows())
        {
            var alias = Directory.CreateSymbolicLink(Path.Combine(_root.FullName, "alias"), sibling.FullName);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => client.BrowseAsync(alias.FullName));
        }
    }

    public void Dispose() => _root.Delete(true);
}
