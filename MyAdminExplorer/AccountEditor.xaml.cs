using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using SentinelPath.Core;

namespace SentinelPath.Wpf;

public partial class AccountEditor : UserControl
{
    private Account? _original;
    public event EventHandler? SaveRequested;
    public event EventHandler? DeleteRequested;
    public event EventHandler? CancelRequested;
    internal string Password => Secret.Password;

    public AccountEditor()
    {
        InitializeComponent();
        StartHour.ItemsSource = Enumerable.Range(0, 24).Select(h => $"{h:00}:00");
        EndHour.ItemsSource = Enumerable.Range(1, 24).Select(h => $"{h:00}:00");
    }

    internal void Clear()
    {
        _original = null;
        Login.Clear();
        Secret.Clear();
        Forbidden.Clear();
        Start.SelectedDate = End.SelectedDate = null;
        Admin.IsChecked = false;
        Parity.SelectedIndex = StartHour.SelectedIndex = EndHour.SelectedIndex = -1;
    }

    internal void Fill(Account? item)
    {
        _original = item;
        var user = item ?? new Account("", false, DateTime.Today, DateTime.Today.AddYears(1), 0, 24, 0, []);
        Heading.Text = item == null ? "Новый пользователь" : "Настройка доступа";
        Login.IsReadOnly = item != null;
        Login.Text = user.Login;
        Secret.Clear();
        PasswordHint.Text = SecurityPresentation.PasswordHint(item, user.IsAdmin);
        Admin.IsChecked = user.IsAdmin;
        Parity.SelectedIndex = user.Parity;
        Start.SelectedDate = user.From;
        End.SelectedDate = user.To;
        StartHour.SelectedIndex = user.FromTime;
        EndHour.SelectedIndex = user.ToTime - 1;
        Forbidden.Text = string.Join(Environment.NewLine, user.Forbidden);
        DeleteButton.Visibility = item == null ? Visibility.Collapsed : Visibility.Visible;
        Scroll.ScrollToHome();
    }

    internal Account Read()
    {
        var name = Login.Text.Trim();
        if (Admin.IsChecked == true)
        {
            return _original == null
                ? new Account(name, true, DateTime.Today, DateTime.Today.AddYears(1), 0, 24, 0, [])
                : _original with { IsAdmin = true };
        }
        if (Start.SelectedDate is not DateTime from || End.SelectedDate is not DateTime to)
            throw new ArgumentException("Укажите обе даты.");
        return new Account(name, false, from, to, StartHour.SelectedIndex,
            EndHour.SelectedIndex + 1, Parity.SelectedIndex,
            Forbidden.Text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
    }

    private void RoleChanged(object sender, RoutedEventArgs e)
    {
        var admin = Admin.IsChecked == true;
        PasswordHint.Text = SecurityPresentation.PasswordHint(_original, admin);
        Restrictions.Visibility = admin ? Visibility.Collapsed : Visibility.Visible;
        Warning.Visibility = admin ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Save(object sender, RoutedEventArgs e) => SaveRequested?.Invoke(this, EventArgs.Empty);
    private void Delete(object sender, RoutedEventArgs e) => DeleteRequested?.Invoke(this, EventArgs.Empty);
    private void Cancel(object sender, RoutedEventArgs e) => CancelRequested?.Invoke(this, EventArgs.Empty);
}
