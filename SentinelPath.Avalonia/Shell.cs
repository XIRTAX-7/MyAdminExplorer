using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using SentinelPath.Core;
using static SentinelPath.Desktop.Ui;

namespace SentinelPath.Desktop;

internal sealed partial class Shell : Window
{
    private readonly DesktopSession? _session;
    private readonly bool _demo;
    private readonly TextBlock _status = Label("", 14, "#B03046", true);
    private int _revision;
    private string _path = "";

    private DesktopSession Session => _session ?? throw new InvalidOperationException("Демонстрация");
    private string UserName => _demo ? Preview.PreviewData.Login : Session.Login;
    private bool Administrator => _demo || Session.IsAdmin;

    internal Shell(string? output, DesktopSession? session = null)
    {
        Title = "SentinelPath";
        using var stream = Avalonia.Platform.AssetLoader.Open(new Uri("avares://SentinelPath.Avalonia/Assets/SentinelPath.ico"));
        Icon = new WindowIcon(stream);
        Width = 1160;
        Height = 760;
        MinWidth = 880;
        MinHeight = 610;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Brush.Parse(Surface);
        _demo = output != null;
        if (output == null) _session = session ?? new DesktopSession();
        else Opened += async (_, _) => await CaptureAsync(output);
        Closed += (_, _) =>
        {
            _loading?.Cancel();
            _session?.SignOut();
        };
        ShowLogin();
    }

    private void Reset()
    {
        _revision++;
        _loading?.Cancel();
        _status.IsVisible = false;
        if (_status.Parent is Panel parent) parent.Children.Remove(_status);
    }

    private void Notify(string message, bool error = true)
    {
        _status.Foreground = Brush.Parse(error ? "#B03046" : Sea);
        _status.Text = message;
        _status.IsVisible = true;
    }

    private void Guard(Action operation)
    {
        try { operation(); }
        catch (Exception ex) { Notify(ex.Message); }
    }

    private static Control Logo(bool light = false) =>
        Row(10, Box(Glyph(Shield, light ? Indigo : "White", 22), light ? "White" : Indigo, 7, 11),
            Label("SentinelPath", 19, light ? "White" : Ink, true));

    private void ShowLogin()
    {
        Reset();
        _path = "";
        bool setup;
        bool migration;
        try
        {
            setup = !_demo && Session.NeedsSetup;
            migration = !_demo && Session.NeedsMigration;
        }
        catch (Exception ex)
        {
            Content = Box(Stack(20, Label("Не удалось открыть хранилище", 24, Ink, true),
                Label(ex.Message), ActionButton("Повторить", ShowLogin, "primary")));
            return;
        }

        var login = new TextBox { InnerLeftContent = Leading(Person), PlaceholderText = "Введите логин" };
        var password = Password();
        var repeat = Password();
        var submit = ActionButton(migration ? "Войти и перенести" : setup ? "Создать администратора" : "Войти", () => Guard(() =>
        {
            if (migration != Session.NeedsMigration || setup != Session.NeedsSetup)
            {
                ShowLogin();
                throw new InvalidOperationException("Список пользователей изменился. Введите данные заново.");
            }
            if (setup && repeat.Text != password.Text)
                throw new ArgumentException("Пароли не совпадают.");
            Session.SignIn(login.Text?.Trim() ?? "", password.Text ?? "", setup);
            password.Text = repeat.Text = "";
            Navigate("");
            if (Session.MigrationWarning.Length > 0) Notify(Session.MigrationWarning);
        }), "primary");
        submit.IsDefault = true;
        submit.HorizontalAlignment = HorizontalAlignment.Stretch;
        submit.HorizontalContentAlignment = HorizontalAlignment.Center;

        submit.Height = 46;
        var heading = Label(migration ? "Перенос профиля" : setup ? "Первый запуск" : "Вход в систему", 27, Ink, true);
        var form = Stack(18, heading);
        if (migration) form.Children.Add(Label(SecurityPresentation.Migration, 14, Muted));
        if (setup) form.Children.Add(Label("Создайте учётную запись администратора.", 14, Muted));
        form.Children.Add(Field("Логин", login));
        form.Children.Add(Field(setup ? "Пароль от 8 символов" : "Пароль", password));
        if (setup) form.Children.Add(Field("Повторите пароль", repeat));
        form.Children.Add(_status);
        form.Children.Add(submit);
        var card = Card(form, 34);
        card.MaxWidth = 414;
        card.Margin = new Thickness(26);
        card.VerticalAlignment = VerticalAlignment.Center;

        var welcome = GridOf("*", "Auto,*,Auto", Logo(true),
            new Viewbox { Child = new WelcomeArt(), Stretch = Stretch.Uniform },
            Stack(14, Label("Доступ к папкам", 33, "White", true),
                Label("Задайте расписание и выберите, какие папки увидит каждый пользователь.", 17, "#E2E6FF")));
        var accent = new Border
        {
            Padding = new Thickness(42, 42, 42, 60), Child = welcome,
            Background = WelcomeArt.Gradient("#2F51E2", "#6C36DE")
        };
        Content = Box(GridOf("47*,53*", "*", accent, new ScrollViewer { Content = card }), Surface, 0, 0);
    }

    private Button Nav(string title, string shape, Action action, bool selected)
    {
        var color = selected ? Active : Muted;
        var stripe = new Border
        {
            Width = 3, Height = 23, CornerRadius = new(3),
            Background = selected ? Brush.Parse(Indigo) : Brushes.Transparent
        };
        var button = ActionButton(Row(11, stripe, Stroke(shape, color, 20), Label(title, 14, color, true)), action, "nav");
        Avalonia.Automation.AutomationProperties.SetName(button, title);
        if (selected) button.Classes.Add("selected");
        return button;
    }

    private void Page(string title, string hint, Control body, string section, Control? action = null)
    {
        Reset();
        var nav = Stack(6, Nav("Проводник", Folder, () => Navigate(_path), section == "files"));
        if (Administrator) nav.Children.Add(Nav("Пользователи", People, () => Accounts(), section == "users"));
        nav.Children.Add(Nav("Пароль", Key, ChangePassword, section == "password"));
        if (Administrator) nav.Children.Add(Nav("Безопасность", "M12 2L3 5V11Q3 18 12 22Q21 18 21 11V5Z M8 11L11 14L16 9",
            Security, section == "security"));
        var identity = Stack(4, CompactLabel(UserName, 15), Label(Administrator ? "Администратор" : "Пользователь", 12, Muted));
        var profile = GridOf("38,11,*", "*", Avatar(UserName), new Border(), identity);
        profile.Margin = new Thickness(7, 9);
        var exitIcon = Stroke(Exit, "#BE123C", 19);
        var logout = ActionButton(Row(10, exitIcon, new TextBlock
        {
            Text = "Выйти", FontWeight = FontWeight.SemiBold, FontSize = 14,
            VerticalAlignment = VerticalAlignment.Center
        }), () => { Session.SignOut(); ShowLogin(); }, "logout");
        Avalonia.Automation.AutomationProperties.SetName(logout, "Выйти");
        if (exitIcon is Viewbox { Child: Avalonia.Controls.Shapes.Path exitShape })
            exitShape.Bind(Avalonia.Controls.Shapes.Shape.StrokeProperty, logout.GetObservable(ForegroundProperty));
        var sidebar = GridOf("*", "Auto,44,*,Auto", Logo(), new Border(), nav,
            Stack(11, new Border { Background = Brush.Parse(Line), Height = 1 }, profile,
                logout));
        var side = Box(sidebar, "White", 14, 0);
        side.Padding = new Thickness(14, 28, 14, 17);
        side.BorderThickness = new Thickness(0, 0, 1, 0);
        side.BorderBrush = Brush.Parse(Line);
        var heading = Stack(6, Label(title, 28, Ink, true));
        if (hint.Length > 0) heading.Children.Add(Label(hint, 14, Muted));
        heading.VerticalAlignment = VerticalAlignment.Center;
        var header = GridOf("*,Auto", "*", heading, action ?? new Border());
        var main = GridOf("*", "Auto,Auto,24,*", header, _status, new Border(), body);
        main.Margin = new Thickness(30);
        _status.Margin = new Thickness(0, 14, 0, 0);
        Content = Box(GridOf("216,*", "*", side, main), Surface, 0, 0);
    }

    private void ChangePassword()
    {
        var current = Password();
        var password = Password();
        var repeat = Password();
        var change = ActionButton("Обновить пароль", () => Guard(() =>
        {
            if (password.Text != repeat.Text) throw new ArgumentException("Пароли не совпадают.");
            Session.ChangePassword(current.Text ?? "", password.Text ?? "");
            current.Text = password.Text = repeat.Text = "";
            Notify("Пароль изменён.", false);
        }), "primary");
        var form = Card(Stack(20, Field("Текущий пароль", current), Field("Новый пароль от 8 символов", password),
            Field("Повторите пароль", repeat), change), padding: 24);
        form.VerticalAlignment = VerticalAlignment.Top;
        form.HorizontalAlignment = HorizontalAlignment.Left;
        form.Width = 460;
        Page("Смена пароля", "", new ScrollViewer { Content = form }, "password");
    }
}
