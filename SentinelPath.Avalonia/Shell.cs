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
    private string UserName => _demo ? "anna" : Session.Login;
    private bool Administrator => _demo || Session.IsAdmin;

    public Shell(string? output)
    {
        Title = "SentinelPath";
        Width = 1100;
        Height = 720;
        MinWidth = 880;
        MinHeight = 610;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Brush.Parse("#F3F6FA");
        _demo = output != null;
        if (output == null) _session = new DesktopSession();
        else Opened += async (_, _) => await CaptureAsync(output);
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

    private static Control Logo() => Row(10, Icon(Shield, Mint, 29), Label("SentinelPath", 22, "#FFFFFF", true));

    private void ShowLogin()
    {
        Reset();
        _path = "";
        bool setup;
        try { setup = !_demo && Session.NeedsSetup; }
        catch (Exception ex)
        {
            Content = Box(Stack(20, Label("Не удалось открыть хранилище", 24, Ink, true),
                Label(ex.Message), ActionButton("Повторить", ShowLogin, "primary")));
            return;
        }

        var login = new TextBox();
        var password = Password();
        var repeat = Password();
        var submit = ActionButton(setup ? "Создать администратора" : "Войти", () => Guard(() =>
        {
            if (setup && repeat.Text != password.Text)
                throw new ArgumentException("Пароли не совпадают.");
            Session.SignIn(login.Text?.Trim() ?? "", password.Text ?? "", setup);
            Navigate("");
        }), "primary");
        submit.IsDefault = true;
        submit.HorizontalAlignment = HorizontalAlignment.Stretch;
        submit.HorizontalContentAlignment = HorizontalAlignment.Center;

        var form = Stack(18, Label(setup ? "Первый запуск" : "Вход в систему", 30, Ink, true),
            Label(setup ? "Задайте логин и пароль администратора." : "Введите данные локальной учётной записи.", 15, Muted),
            Field("Логин", login), Field(setup ? "Пароль от 8 символов" : "Пароль", password));
        if (setup) form.Children.Add(Field("Повторите пароль", repeat));
        form.Children.Add(_status);
        form.Children.Add(submit);
        form.MaxWidth = 360;
        form.Margin = new Thickness(32);
        form.VerticalAlignment = VerticalAlignment.Center;
        var welcome = GridOf("*", "Auto,*,Auto", Logo(),
            Stack(22, Icon(Shield, Mint, 78), Label("Доступ к файлам\nпо вашим правилам", 32, "#FFFFFF", true),
                Label("Управляйте доступом к папкам и временем работы пользователей.", 17, "#B3C4D8")),
            Label("Локальное хранилище   /   Avalonia", 13, "#A4BACF"));
        welcome.Children[1].VerticalAlignment = VerticalAlignment.Center;
        ((StackPanel)welcome.Children[1]).Children[0].HorizontalAlignment = HorizontalAlignment.Left;
        Content = Box(GridOf("46*,54*", "*", Box(welcome, Navy, 46, 0), new ScrollViewer { Content = form }), "#F3F6FA", 0, 0);
    }

    private Button Nav(string title, string shape, Action action, bool selected)
    {
        var button = ActionButton(Row(14, Icon(shape, selected ? Mint : "#B9CADD"), Label(title, 15, "#E2EFF9", true)), action, "nav");
        if (selected) button.Classes.Add("selected");
        return button;
    }

    private void Page(string title, string hint, Control body, string section, Control? action = null)
    {
        Reset();
        var nav = Stack(7, Nav("Проводник", Folder, () => Navigate(_path), section == "files"));
        if (Administrator) nav.Children.Add(Nav("Пользователи", People, () => Accounts(), section == "users"));
        nav.Children.Add(Nav("Пароль", Key, ChangePassword, section == "password"));
        var sidebar = GridOf("*", "Auto,56,*,Auto", Logo(), new Border(), nav,
            Stack(8, Label(UserName, 16, "#FFFFFF", true),
                Label(Administrator ? "Администратор" : "Пользователь", 13, "#B9CADD"),
                ActionButton("Выйти", () => { Session.SignOut(); ShowLogin(); }, "nav")));
        var header = GridOf("*,Auto", "*", Stack(6, Label(title, 28, Ink, true), Label(hint, 14, Muted)), action ?? new Border());
        var main = GridOf("*", "Auto,Auto,24,*", header, _status, new Border(), body);
        main.Margin = new Thickness(30);
        _status.Margin = new Thickness(0, 14, 0, 0);
        Content = Box(GridOf("244,*", "*", Box(sidebar, Navy, 21, 0), main), "#F3F6FA", 0, 0);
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
        var form = Box(Stack(18, Field("Текущий пароль", current), Field("Новый пароль от 8 символов", password),
            Field("Повторите пароль", repeat), change), padding: 24);
        form.MaxWidth = 480;
        form.HorizontalAlignment = HorizontalAlignment.Left;
        form.Width = 460;
        Page("Смена пароля", UserName, new ScrollViewer { Content = form }, "password");
    }
}
