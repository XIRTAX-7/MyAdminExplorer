using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using SentinelPath.Core;
using SentinelPath.Desktop;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(SentinelPath.UiTests.TestApp))]

namespace SentinelPath.UiTests;

public static class TestApp
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().WithInterFont().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}

public sealed class InteractionTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sentinel-ui-");
    private readonly DesktopSession _session;
    private readonly Shell _window;

    public InteractionTests()
    {
        _session = new DesktopSession(Path.Combine(_directory.FullName, "profile.db"), new TestProfileKeys());
        _window = new Shell(null, _session);
        _window.Show();
        _window.UpdateLayout();
    }

    [AvaloniaFact]
    public void PrimaryButtonHasDistinctHoverPressedAndDisabledStates()
    {
        var button = Primary();
        var presenter = button.GetVisualDescendants().OfType<ContentPresenter>()
            .First();
        Color Background() => Assert.IsAssignableFrom<ISolidColorBrush>(presenter.Background).Color;

        var point = Center(button);
        var normal = Background();
        _window.MouseMove(point);
        var hover = Background();
        _window.MouseDown(point, MouseButton.Left);
        var pressed = Background();
        _window.MouseMove(new Point(1, 1));
        _window.MouseUp(new Point(1, 1), MouseButton.Left);
        Assert.Equal(Color.Parse("#4F46E5"), normal);
        Assert.Equal(Color.Parse("#4338CA"), hover);
        Assert.Equal(Color.Parse("#312E81"), pressed);
        Assert.Equal(normal, Background());
        button.IsEnabled = false;
        Assert.True(button.Opacity < 1 || Background() != normal);
        Click(button);
        Assert.True(_session.NeedsSetup);
    }

    [AvaloniaFact]
    public void SetupRequiresMatchingPasswordsAndShowsActiveNavigation()
    {
        var inputs = _window.GetVisualDescendants().OfType<TextBox>().ToArray();
        Assert.Equal(3, inputs.Length);
        inputs[0].Text = "owner";
        inputs[1].Text = "example-123";
        inputs[2].Text = "wrong";
        Click(Primary());
        Assert.True(_session.NeedsSetup);
        Assert.Contains(_window.GetVisualDescendants().OfType<TextBlock>(),
            t => t.IsVisible && t.Text == "Пароли не совпадают.");
        inputs[2].Text = inputs[1].Text;
        Click(Primary());
        Assert.True(_session.IsAdmin);
        var selected = Assert.Single(Buttons(), b => b.Classes.Contains("selected"));
        Assert.Contains(selected.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Проводник");
    }

    [AvaloniaFact]
    public void KeyboardFocusIsVisibleAtMinimumWindowSize()
    {
        _window.Width = _window.MinWidth;
        _window.Height = _window.MinHeight;
        _window.UpdateLayout();
        var button = Primary();
        Assert.True(button.Focus(NavigationMethod.Tab));
        var presenter = button.GetVisualDescendants().OfType<ContentPresenter>()
            .First();
        Assert.True(presenter.BoxShadow.Count > 0);
        Assert.True(_window.Bounds.Contains(Center(button)));
    }

    [AvaloniaFact]
    public void NavigationMovesSelectionAndLogoutClearsAdministratorControls()
    {
        var fields = _window.GetVisualDescendants().OfType<TextBox>().ToArray();
        fields[0].Text = "owner";
        fields[1].Text = fields[2].Text = "example-123";
        Click(Primary());
        Button Navigation(string label) => Buttons().Single(b => b.Classes.Contains("nav") &&
            b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == label));
        Click(Navigation("Пользователи"));
        Assert.Contains("selected", Navigation("Пользователи").Classes);
        Assert.DoesNotContain("selected", Navigation("Проводник").Classes);
        var logout = Assert.Single(Buttons(), b => b.Classes.Contains("logout"));
        var label = Assert.Single(logout.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Выйти");
        var presenter = logout.GetVisualDescendants().OfType<ContentPresenter>().First();
        Color Background() => Assert.IsAssignableFrom<ISolidColorBrush>(presenter.Background).Color;
        Color Foreground() => Assert.IsAssignableFrom<ISolidColorBrush>(label.Foreground).Color;
        Assert.True(logout.Bounds.Width >= 175);
        Assert.True(logout.Bounds.Height >= 40);
        Assert.Equal(Color.Parse("#FFF1F2"), Background());
        Assert.Equal(Color.Parse("#BE123C"), Foreground());
        Assert.True(logout.Focus(NavigationMethod.Tab));
        Assert.True(presenter.BoxShadow.Count > 0);
        var center = Center(logout);
        _window.MouseMove(center);
        Assert.Equal(Color.Parse("#FFE4E6"), Background());
        _window.MouseDown(center, MouseButton.Left);
        Assert.Equal(Color.Parse("#9F1239"), Background());
        Assert.Equal(Colors.White, Foreground());
        _window.MouseUp(center, MouseButton.Left);
        _window.UpdateLayout();
        Assert.Empty(_session.Login);
        Assert.DoesNotContain(Buttons(), b => b.Classes.Contains("nav"));
        Assert.Equal("Войти", Primary().Content);
    }

    [AvaloniaFact]
    public void BackupCreationRefreshesAuditAndRestoreRequiresConfirmationAndSignsOut()
    {
        var fields = _window.GetVisualDescendants().OfType<TextBox>().ToArray();
        fields[0].Text = "owner";
        fields[1].Text = fields[2].Text = "example-123";
        Click(Primary());
        Click(Buttons().Single(b => b.Classes.Contains("nav") &&
            b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Безопасность")));
        Assert.Empty(_window.GetVisualDescendants().OfType<ComboBox>());
        Click(Primary());
        var copies = Assert.Single(_window.GetVisualDescendants().OfType<ComboBox>());
        Assert.Equal(Assert.Single(_session.Backups()), copies.SelectedItem);
        Assert.Contains(_window.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Создание копии");

        Button Action(string text) => Buttons().Single(b => b.Content as string == text);
        Click(Action("Восстановить…"));
        Click(Action("Отмена"));
        Assert.True(_session.IsAdmin);
        Click(Action("Восстановить…"));
        Assert.True(_session.IsAdmin);
        var secret = Assert.Single(_window.GetVisualDescendants().OfType<TextBox>());
        secret.Text = "example-123";
        Click(Action("Восстановить и выйти"));
        Assert.Empty(_session.Login);
        Assert.Equal("Войти", Primary().Content);
        Assert.DoesNotContain(Buttons(), b => b.Classes.Contains("nav"));
    }

    private IEnumerable<Button> Buttons() => _window.GetVisualDescendants().OfType<Button>();
    private Button Primary() => Buttons().Single(b => b.Classes.Contains("primary"));
    private Point Center(Control button) =>
        button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), _window)!.Value;

    private void Click(Button button)
    {
        _window.UpdateLayout();
        var point = Center(button);
        _window.MouseMove(point);
        _window.MouseDown(point, MouseButton.Left);
        _window.MouseUp(point, MouseButton.Left);
        _window.UpdateLayout();
    }

    public void Dispose()
    {
        _window.Close();
        _directory.Delete(true);
    }
}
