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
    private bool _migration;
    private CancellationTokenSource? _request;
    private IReadOnlyList<Entry> _entries = [];
    private string _folder = "";

    public MainWindow() : this(new DesktopSession(), false) { }

    internal MainWindow(DesktopSession session, bool preview)
    {
        _session = session;
        InitializeComponent();
        AccountsPane.Notice += ShowNotice;
        SecurityPane.Notice += ShowNotice;
        SecurityPane.Restored += () => ShowLogin(false);
        ShowLogin(!preview && session.NeedsSetup, !preview && session.NeedsMigration);
        Loaded += (_, _) => Login.Focus();
        Closed += (_, _) =>
        {
            _request?.Cancel();
            _session.SignOut();
        };
    }

    private void ShowPane(FrameworkElement pane, Button? selected)
    {
        _request?.Cancel();
        Notice.Text = "";
        Current.Clear();
        NewPassword.Clear();
        ConfirmPassword.Clear();
        AccountsPane.Clear();
        SecurityPane.Clear();
        _entries = [];
        Search.Clear();
        Files.ItemsSource = null;
        Location.Clear();
        _folder = "";


        foreach (var view in new FrameworkElement[] { LoginPane, ExplorerPane, AccountsPane, PasswordPane, SecurityPane })
        {
            view.Visibility = pane == view ? Visibility.Visible : Visibility.Collapsed;
        }

        foreach (var tab in new[] { ExplorerTab, AccountsTab, PasswordTab, SecurityTab })
        {
            tab.Tag = tab == selected ? "Active" : null;
        }
    }

    private void ShowLogin(bool setup, bool migration = false)
    {
        ShowPane(LoginPane, null);
        Identity.Text = "";
        Role.Text = "";
        Rail.Width = new GridLength(47d / 53, GridUnitType.Star);
        Navigation.Visibility = Visibility.Collapsed;
        Welcome.Visibility = Visibility.Visible;
        _migration = migration;
        LoginHint.Text = migration ? SecurityPresentation.Migration : "Создайте учётную запись администратора.";
        LoginTitle.Text = migration ? "Перенос профиля" : setup ? "Первый запуск" : "Вход в систему";
        LoginHint.Visibility = setup || migration ? Visibility.Visible : Visibility.Collapsed;
        SecretLabel.Text = setup ? "Пароль от 8 символов" : "Пароль";
        Confirmation.Visibility = setup ? Visibility.Visible : Visibility.Collapsed;
        Submit.Content = migration ? "Войти и перенести" : setup ? "Создать администратора" : "Войти";
        Login.Clear();
        Login.Focus();
    }

    private void ShowNavigation(string login, bool admin)
    {
        Rail.Width = new GridLength(216);
        Initial.Text = System.Globalization.StringInfo.GetNextTextElement(login).ToUpperInvariant();
        Welcome.Visibility = Visibility.Collapsed;
        Navigation.Visibility = Visibility.Visible;
        SecurityTab.Visibility = AccountsTab.Visibility = admin ? Visibility.Visible : Visibility.Collapsed;
        Identity.Text = login;
        Role.Text = admin ? "Администратор" : "Пользователь";
    }

    private async void SignIn(object sender, RoutedEventArgs e)
    {
        try
        {
            var setup = _session.NeedsSetup;
            var migration = _session.NeedsMigration;
            if (_migration != migration || setup != (Confirmation.Visibility == Visibility.Visible))
            {
                ShowLogin(setup, migration);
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
            if (_session.MigrationWarning.Length > 0 && Navigation.IsVisible)
            {
                ShowNotice(_session.MigrationWarning, true);
            }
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
        ShowLogin(_session.NeedsSetup, _session.NeedsMigration);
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

    private void OpenSecurity(object sender, RoutedEventArgs e)
    {
        ShowPane(SecurityPane, SecurityTab);
        SecurityPane.Open(_session);
    }

    private void OpenUsers(object sender, RoutedEventArgs e)
    {
        try
        {
            var users = _session.Users();
            ShowPane(AccountsPane, AccountsTab);
            AccountsPane.ShowUsers(_session, users, _session.Login);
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
        Summary.Text = "";
        EmptyFolder.Text = "Загрузка…";
        RetryRoots.Visibility = Visibility.Collapsed;
        Search.IsEnabled = false;
        Location.Text = path;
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
                EmptyFolder.Text = "";
                RetryRoots.Visibility = Visibility.Visible;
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
        Search.IsEnabled = true;
        UpButton.IsEnabled = path.Length > 0;
        _entries = entries;
        ApplyFilter();
    }

    private void FilterFiles(object sender, TextChangedEventArgs e) => ApplyFilter();

    private void ApplyFilter()
    {
        var rows = _entries.Where(e => e.Name.Contains(Search.Text, StringComparison.OrdinalIgnoreCase))
            .Select(e => new FileRow(e)).ToArray();
        Files.ItemsSource = rows;
        Summary.Text = $"Объектов  ·  {rows.Length}";
        EmptyFolder.Text = rows.Length > 0 ? "" : _entries.Count == 0 ? "Папка пуста" : "Ничего не найдено";
    }

    private void FileSelected(object sender, SelectionChangedEventArgs e) =>
        SelectionCount.Text = Files.SelectedItem == null ? "" : "Выбрано  ·  1";

    private async void RefreshFolder(object sender, RoutedEventArgs e) => await BrowseAsync(_folder);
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

    private void Error(Exception error) => ShowNotice(error.Message, true);

    private void Success(string message) => ShowNotice(message, false);

    private void ShowNotice(string message, bool error)
    {
        Notice.Foreground = error ? Brushes.Firebrick : (Brush)FindResource("Accent");
        Notice.Text = message;
    }

    private sealed record FileRow(Entry Entry)
    {
        private (string Color, string Kind) Icon => Entry.IsDirectory
            ? ("#3776EA", "Папка")
            : Path.GetExtension(Entry.Name).ToLowerInvariant() switch
            {
                ".pdf" => ("#EA5366", "Документ PDF"),
                ".xls" or ".xlsx" or ".csv" => ("#12A579", "Таблица"),
                ".doc" or ".docx" or ".rtf" => ("#3776EA", "Документ"),
                ".jpg" or ".jpeg" or ".png" or ".svg" => ("#9464E4", "Изображение"),
                ".zip" or ".7z" or ".rar" => ("#DD860C", "Архив"),
                _ => ("#7787A8", "Файл")
            };

        public string Color => Icon.Color;
        public string Kind => Icon.Kind;

        public string Shape => Entry.IsDirectory
            ? "M1 4Q1 2 4 2H10L13 5H24Q27 5 27 8V19Q27 22 24 22H4Q1 22 1 19Z"
            : "M6 1H15L22 8V21Q22 23 20 23H6Q4 23 4 21V3Q4 1 6 1Z M14 3V9H20Z M8 12V14H18V12Z M8 16V18H15V16Z";

        public string? Highlight => Entry.IsDirectory
            ? "M1 11Q1 8 4 8H24Q27 8 27 11V20Q27 23 24 23H4Q1 23 1 20Z"
            : null;

        public string Size => Entry.Size switch
        {
            null => "—",
            >= 1073741824 => $"{Entry.Size / 1073741824d:0.#} ГБ",
            >= 1048576 => $"{Entry.Size / 1048576d:0.#} МБ",
            >= 1024 => $"{Entry.Size / 1024d:0.#} КБ",
            _ => $"{Entry.Size} Б"
        };
    }
}
