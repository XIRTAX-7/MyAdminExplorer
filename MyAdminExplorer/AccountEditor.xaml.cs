using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using SentinelPath.Core;

namespace SentinelPath.Wpf;

public partial class AccountEditor : UserControl
{
    public event EventHandler? SaveRequested;
    public event EventHandler? DeleteRequested;
    internal bool Creating { get; private set; }
    internal string Password => Secret.Password;

    public AccountEditor()
    {
        InitializeComponent();
        StartHour.ItemsSource = Enumerable.Range(0, 24).Select(h => $"{h:00}:00");
        EndHour.ItemsSource = Enumerable.Range(1, 24).Select(h => $"{h:00}:00");
    }

    internal void Fill(Account? item, bool own)
    {
        Creating = item is null;
        var user = item ?? new Account("", false, DateTime.Today, DateTime.Today.AddYears(1), 0, 24, 0, []);
        Heading.Text = Creating ? "Новая учётная запись" : own ? "Ваш профиль · только чтение" : "Параметры доступа";
        Form.IsEnabled = !own;
        Login.IsReadOnly = !Creating;
        Login.Text = user.Login;
        Secret.Clear();
        PasswordHint.Text = Creating ? "Пароль · от 8 символов" : "Новый пароль · оставьте пустым, чтобы сохранить старый";
        Role.SelectedIndex = user.IsAdmin ? 1 : 0;
        Parity.SelectedIndex = user.Parity;
        Start.SelectedDate = user.From;
        End.SelectedDate = user.To;
        StartHour.SelectedIndex = user.FromTime;
        EndHour.SelectedIndex = user.ToTime - 1;
        Forbidden.Text = string.Join(Environment.NewLine, user.Forbidden);
        DeleteButton.Visibility = Creating || own ? Visibility.Collapsed : Visibility.Visible;
        SaveButton.Visibility = own ? Visibility.Collapsed : Visibility.Visible;
        Scroll.ScrollToHome();
        if (Creating && IsVisible)
        {
            Login.Focus();
        }
    }

    internal Account Read()
    {
        if (Start.SelectedDate is not DateTime from || End.SelectedDate is not DateTime to)
        {
            throw new ArgumentException("Укажите обе даты доступа.");
        }

        return new Account(Login.Text, Role.SelectedIndex == 1, from, to, StartHour.SelectedIndex,
            EndHour.SelectedIndex + 1, Parity.SelectedIndex,
            Forbidden.Text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries));
    }

    private void RoleChanged(object sender, SelectionChangedEventArgs e)
    {
        var admin = Role.SelectedIndex == 1;
        foreach (var field in new Control[] { Parity, Start, End, StartHour, EndHour, Forbidden })
        {
            field.IsEnabled = !admin;
        }

        RulesHint.Text = !admin
            ? "Запреты · полный путь или имя папки в каждой строке"
            : "У администратора нет ограничений по времени и папкам в SentinelPath.";
    }

    private void Save(object sender, RoutedEventArgs e) => SaveRequested?.Invoke(this, EventArgs.Empty);
    private void Delete(object sender, RoutedEventArgs e) => DeleteRequested?.Invoke(this, EventArgs.Empty);
}
