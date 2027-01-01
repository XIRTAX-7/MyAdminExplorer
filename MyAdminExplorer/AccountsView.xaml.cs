using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using SentinelPath.Core;

namespace SentinelPath.Wpf;

public partial class AccountsView : UserControl
{
    private DesktopSession? _session;
    private IReadOnlyList<Account> _users = [];
    private string _login = "";
    private Account? _editing;
    public event Action<string, bool>? Notice;

    public AccountsView() => InitializeComponent();

    internal void ShowUsers(DesktopSession session, IReadOnlyList<Account> users, string login)
    {
        _session = session;
        _users = users;
        _login = login;
        _editing = null;
        Editor.Clear();
        Filter.Clear();
        Render();
        ShowPage(DirectoryPanel);
    }

    internal void Edit(Account? user)
    {
        _editing = user;
        Editor.Fill(user);
        ShowPage(Editor);
    }

    internal void Clear()
    {
        _session = null;
        _users = [];
        _editing = null;
        _login = "";
        DeleteName.Text = "";
        Editor.Clear();
        Filter.Clear();
        Rows.ItemsSource = null;
        ShowPage(DirectoryPanel);
    }

    private void ShowPage(FrameworkElement page)
    {
        DirectoryPanel.Visibility = Editor.Visibility = Confirm.Visibility = Visibility.Collapsed;
        page.Visibility = Visibility.Visible;
        Notice?.Invoke("", false);
    }

    private void Render()
    {
        var matches = _users.Where(user => user.Login.Contains(Filter.Text, StringComparison.OrdinalIgnoreCase))
            .Select(user => new AccountRow(user, user.Login.Equals(_login, StringComparison.OrdinalIgnoreCase))).ToArray();
        Rows.ItemsSource = matches;
        Empty.Visibility = matches.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        Scroll.ScrollToHome();
    }

    private void Search(object sender, TextChangedEventArgs e)
    {
        if (Rows != null) Render();
    }

    private void Add(object sender, RoutedEventArgs e) => Edit(null);
    private void EditRow(object sender, RoutedEventArgs e) => Edit(((AccountRow)((Button)sender).DataContext).User);
    private void Cancel(object? sender, EventArgs e) => Refresh();
    private void Back(object sender, RoutedEventArgs e) => Edit(_editing);

    private void ConfirmDelete(object? sender, EventArgs e)
    {
        if (_editing == null) return;
        DeleteName.Text = _editing.Login;
        Editor.Clear();
        ShowPage(Confirm);
    }

    private void Save(object? sender, EventArgs e) =>
        Refresh(s => s.Save(Editor.Read(), Editor.Password, _editing == null), "Изменения сохранены.");

    private void Delete(object sender, RoutedEventArgs e)
    {
        if (_editing != null) Refresh(s => s.Delete(_editing.Login), "Учётная запись удалена.");
    }

    private void Refresh(Action<DesktopSession>? update = null, string? message = null)
    {
        if (_session == null) return;
        try
        {
            update?.Invoke(_session);
            ShowUsers(_session, _session.Users(), _login);
            if (message != null) Notice?.Invoke(message, false);
        }
        catch (Exception ex)
        {
            Notice?.Invoke(ex.Message, true);
        }
    }

    private sealed record AccountRow(Account User, bool Self)
    {
        private static readonly string[] Days = ["Все дни", "Нечётные дни", "Чётные дни"];
        private static readonly (string Tint, string Color)[] Palette =
        [
            ("#D9F8F3", "#07756A"), ("#FFEBDB", "#9E4610"), ("#E6E5FF", "#4338CA"),
            ("#FCE6F4", "#A42C75"), ("#DBEDFF", "#1B60C6")
        ];

        public string Initial => StringInfo.GetNextTextElement(User.Login).ToUpperInvariant();
        public string Tint => Palette[User.Login[0] % Palette.Length].Tint;
        public string Color => Palette[User.Login[0] % Palette.Length].Color;
        public string Role => User.IsAdmin ? "Администратор" : "Пользователь";
        public string RoleTint => User.IsAdmin ? "#EDEBFF" : "#E0F7EF";
        public string RoleColor => User.IsAdmin ? "#4338CA" : "#047459";
        public string Access => User.IsAdmin ? "Без ограничений" : Days[User.Parity];
        public string Period => $"{User.From:dd.MM.yy} {User.FromTime:00}:00 — {User.To:dd.MM.yy} {User.ToTime:00}:00";
        public string Blocks => User.IsAdmin ? "—" : User.Forbidden.Length.ToString();
        public string EditHint => $"Изменить {User.Login}";
        public Visibility HasPeriod => User.IsAdmin ? Visibility.Collapsed : Visibility.Visible;
        public Visibility Own => Self ? Visibility.Visible : Visibility.Collapsed;
        public Visibility Editable => Self ? Visibility.Collapsed : Visibility.Visible;
    }
}
