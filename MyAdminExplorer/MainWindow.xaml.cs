using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SentinelPath.Core;

namespace SentinelPath.Wpf;

public partial class MainWindow : Window
{
    private readonly DesktopSession _session;
    private CancellationTokenSource? _request;
    private string _folder = "";

    public MainWindow() : this(new DesktopSession(), false) { }

    internal MainWindow(DesktopSession session, bool preview)
    {
        _session = session;
        InitializeComponent();
        ShowLogin(!preview && session.NeedsSetup);
        Loaded += (_, _) => Login.Focus();
        Closed += (_, _) => _request?.Cancel();
    }

    private void ShowPane(FrameworkElement pane, Button? selected)
    {
        _request?.Cancel();
        Notice.Text = "";
        Current.Clear();
        NewPassword.Clear();
        ConfirmPassword.Clear();
        Accounts.ItemsSource = null;
        Files.ItemsSource = null;
        Location.Clear();
        _folder = "";
        Editor.Fill(null, false);

        foreach (var view in new FrameworkElement[] { LoginPane, ExplorerPane, AccountsPane, PasswordPane })
        {
            view.Visibility = pane == view ? Visibility.Visible : Visibility.Collapsed;
        }

        foreach (var tab in new[] { ExplorerTab, AccountsTab, PasswordTab })
        {
            tab.Background = tab == selected ? (Brush)FindResource("Accent") : Brushes.Transparent;
        }
    }

    private void ShowLogin(bool setup)
    {
        ShowPane(LoginPane, null);
        Identity.Text = "";
        Role.Text = "";
        Sidebar.Width = 324;
        Navigation.Visibility = Visibility.Collapsed;
        Welcome.Visibility = Visibility.Visible;
        LoginTitle.Text = setup ? "Первый запуск" : "Вход в систему";
        LoginHint.Text = setup
            ? "Создайте администратора. Введите логин и пароль длиной от 8 символов."
            : "Введите данные локальной учётной записи SentinelPath.";
        Confirmation.Visibility = setup ? Visibility.Visible : Visibility.Collapsed;
        Submit.Content = setup ? "Создать администратора" : "Войти";
        Login.Clear();
        Login.Focus();
    }

    private void ShowNavigation(string login, bool admin)
    {
        Sidebar.Width = 234;
        Welcome.Visibility = Visibility.Collapsed;
        Navigation.Visibility = Visibility.Visible;
        AccountsTab.Visibility = admin ? Visibility.Visible : Visibility.Collapsed;
        Identity.Text = login;
        Role.Text = admin ? "Администратор" : "Пользователь";
    }

    private async void SignIn(object sender, RoutedEventArgs e)
    {
        try
        {
            var setup = _session.NeedsSetup;
            if (setup != (Confirmation.Visibility == Visibility.Visible))
            {
                ShowLogin(setup);
                throw new InvalidOperationException("Список пользователей изменился. Введите данные заново.");
            }

            if (setup && Secret.Password != Repeat.Password)
            {
                throw new ArgumentException("Пароли не совпадают.");
            }

            _session.SignIn(Login.Text, Secret.Password, setup);
            Secret.Clear();
            Repeat.Clear();
            ShowNavigation(_session.Login, _session.IsAdmin);
            Login.Clear();
            ShowPane(ExplorerPane, ExplorerTab);
            await BrowseAsync("");
        }
        catch (Exception error)
        {
            Error(error);
            Secret.Clear();
            Repeat.Clear();
        }
    }

    private void SignOut(object sender, RoutedEventArgs e)
    {
        _session.SignOut();
        ShowLogin(_session.NeedsSetup);
    }

    private void OpenPassword(object sender, RoutedEventArgs e)
    {
        ShowPane(PasswordPane, PasswordTab);
        Current.Focus();
    }

    private void ChangePassword(object sender, RoutedEventArgs e)
    {
        try
        {
            if (NewPassword.Password != ConfirmPassword.Password)
            {
                throw new ArgumentException("Новые пароли не совпадают.");
            }

            _session.ChangePassword(Current.Password, NewPassword.Password);
            Success("Пароль изменён.");
        }
        catch (Exception error)
        {
            Error(error);
        }
        finally
        {
            Current.Clear();
            NewPassword.Clear();
            ConfirmPassword.Clear();
        }
    }

    private void OpenUsers(object sender, RoutedEventArgs e)
    {
        try
        {
            var users = _session.Users();
            ShowPane(AccountsPane, AccountsTab);
            ListUsers(users);
        }
        catch (Exception error)
        {
            Error(error);
        }
    }

    private void ListUsers(IReadOnlyList<Account> users, string? selected = null)
    {
        Accounts.ItemsSource = users;
        Accounts.SelectedItem = users.FirstOrDefault(u => u.Login == selected)
            ?? users.FirstOrDefault(u => u.Login != Identity.Text) ?? users.FirstOrDefault();
    }

    private void SelectUser(object sender, SelectionChangedEventArgs e)
    {
        Notice.Text = "";
        if (Accounts.SelectedItem is Account account)
        {
            Editor.Fill(account, account.Login == Identity.Text);
        }
    }

    private void CreateUser(object sender, RoutedEventArgs e)
    {
        Notice.Text = "";
        Accounts.SelectedItem = null;
        Editor.Fill(null, false);
    }

    private void SaveUser(object? sender, EventArgs e)
    {
        try
        {
            var account = Editor.Read();
            _session.Save(account, Editor.Password, Editor.Creating);
            ListUsers(_session.Users(), account.Login);
            Success("Учётная запись сохранена.");
        }
        catch (Exception error)
        {
            Error(error);
        }
    }

    private void DeleteUser(object? sender, EventArgs e)
    {
        if (Accounts.SelectedItem is not Account account ||
            MessageBox.Show(this, $"Удалить учётную запись «{account.Login}»?", "Удаление пользователя",
                MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            _session.Delete(account.Login);
            ListUsers(_session.Users());
            Success("Учётная запись удалена.");
        }
        catch (Exception error)
        {
            Error(error);
        }
    }

    private async void OpenExplorer(object sender, RoutedEventArgs e)
    {
        ShowPane(ExplorerPane, ExplorerTab);
        await BrowseAsync("");
    }

    private async Task BrowseAsync(string path)
    {
        _request?.Cancel();
        using var request = new CancellationTokenSource();
        _request = request;
        Notice.Text = "";
        Summary.Text = "Загрузка…";
        Files.ItemsSource = null;
        try
        {
            var entries = await _session.BrowseAsync(path, request.Token);
            if (!request.IsCancellationRequested)
            {
                ListFiles(path.Length == 0 ? "" : Path.GetFullPath(path), entries);
            }
        }
        catch (Exception error)
        {
            if (!request.IsCancellationRequested)
            {
                Summary.Text = "Папка недоступна.";
                Location.Text = _folder;
                Error(error);
            }
        }
        finally
        {
            if (_request == request)
            {
                _request = null;
            }
        }
    }

    private void ListFiles(string path, IReadOnlyList<Entry> entries)
    {
        Location.Text = _folder = path;
        UpButton.IsEnabled = path.Length > 0;
        Files.ItemsSource = entries.Select(e => new FileRow(e)).ToArray();
        Summary.Text = entries.Count == 0 ? "Нет доступных объектов." : $"Объектов в списке — {entries.Count:N0}";
    }

    private async void Roots(object sender, RoutedEventArgs e) => await BrowseAsync("");
    private async void Up(object sender, RoutedEventArgs e) =>
        await BrowseAsync(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(_folder)) ?? "");
    private async void Navigate(object sender, RoutedEventArgs e) => await BrowseAsync(Location.Text);

    private async void LocationKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            await BrowseAsync(Location.Text);
        }
    }

    private async void EnterFolder(object sender, MouseButtonEventArgs e)
    {
        if (sender is ListBoxItem { Content: FileRow { Entry.IsDirectory: true } row })
        {
            await BrowseAsync(row.Entry.Path);
        }
    }

    private async void FileKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Files.SelectedItem is FileRow { Entry.IsDirectory: true } row)
        {
            e.Handled = true;
            await BrowseAsync(row.Entry.Path);
        }
    }

    private void Error(Exception error)
    {
        Notice.Foreground = Brushes.Firebrick;
        Notice.Text = error.Message;
    }

    private void Success(string message)
    {
        Notice.Foreground = (Brush)FindResource("Accent");
        Notice.Text = message;
    }

    private sealed record FileRow(Entry Entry)
    {
        public string Icon => Entry.IsDirectory ? "M1,4 H8 L10,7 H19 V18 H1 Z M1,9 H19" : "M3,2 H12 L17,7 V19 H3 Z M12,2 V7 H17";
        public string Size => Entry.Size switch
        {
            null => "—",
            < 1024 => $"{Entry.Size} Б",
            < 1048576 => $"{Entry.Size / 1024d:N1} КБ",
            < 1073741824 => $"{Entry.Size / 1048576d:N1} МБ",
            _ => $"{Entry.Size / 1073741824d:N1} ГБ",
        };
    }
}
