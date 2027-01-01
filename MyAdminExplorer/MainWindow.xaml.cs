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
    private IReadOnlyList<Entry> _entries = [];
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
        _entries = [];
        Search.Clear();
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
            tab.Tag = tab == selected ? "Active" : null;
        }
    }

    private void ShowLogin(bool setup)
    {
        ShowPane(LoginPane, null);
        Identity.Text = "";
        Role.Text = "";
        Rail.Width = new GridLength(0.85, GridUnitType.Star);
        Navigation.Visibility = Visibility.Collapsed;
        Welcome.Visibility = Visibility.Visible;
        LoginTitle.Text = setup ? "Первый запуск" : "Вход в систему";
        LoginHint.Text = setup
            ? "Создайте администратора. Введите логин и пароль длиной от 8 символов."
            : "Используйте локальную учётную запись.";
        Confirmation.Visibility = setup ? Visibility.Visible : Visibility.Collapsed;
        Submit.Content = setup ? "Создать администратора" : "Войти";
        Login.Clear();
        Login.Focus();
    }

    private void ShowNavigation(string login, bool admin)
    {
        Rail.Width = new GridLength(216);
        Initial.Text = System.Globalization.StringInfo.GetNextTextElement(login).ToUpperInvariant();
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
        _entries = [];
        Search.Clear();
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
        _entries = entries;
        ApplyFilter();
    }

    private void FilterFiles(object sender, TextChangedEventArgs e) => ApplyFilter();

    private void ApplyFilter()
    {
        var rows = _entries.Where(e => e.Name.Contains(Search.Text, StringComparison.CurrentCultureIgnoreCase))
            .Select(e => new FileRow(e)).ToArray();
        Files.ItemsSource = rows;
        Summary.Text = rows.Length == 0
            ? Search.Text.Length > 0 ? "Совпадений нет" : "Нет доступных объектов"
            : $"Папки — {rows.Count(r => r.Entry.IsDirectory):N0}     •     Файлы — {rows.Count(r => !r.Entry.IsDirectory):N0}";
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
        private string Extension => Path.GetExtension(Entry.Name).TrimStart('.').ToUpperInvariant();

        public string Kind => Entry.IsDirectory
            ? Path.GetPathRoot(Entry.Path) == Entry.Path ? "Диск" : "Папка"
            : Extension.Length == 0 ? "Файл" : $"Файл {Extension}";

        public string Color => Entry.IsDirectory ? "#3B82F6" : Extension switch
        {
            "XLS" or "XLSX" or "CSV" => "#059669",
            "PDF" => "#EF4444",
            "PPT" or "PPTX" => "#EA6B30",
            "DOC" or "DOCX" => "#356AE6",
            "PNG" or "JPG" or "SVG" => "#8B5CF6",
            _ => "#64748B"
        };

        public string Shape => Entry.IsDirectory
            ? "M1,6 Q1,3 4,3 H9 L12,6 H20 Q23,6 23,9 V18 Q23,21 20,21 H4 Q1,21 1,18 Z"
            : "M4,4 Q4,1 7,1 H15 L21,7 V20 Q21,23 18,23 H7 Q4,23 4,20 Z";

        public string Highlight => Entry.IsDirectory
            ? "M1,10 Q1,8 4,8 H20 Q23,8 23,10 V18 Q23,21 20,21 H4 Q1,21 1,18 Z"
            : "M15,1 V7 H21 Z";

        public string Detail => Entry.IsDirectory ? "M0,0" : "M8,12 H17 M8,16 H15";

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
