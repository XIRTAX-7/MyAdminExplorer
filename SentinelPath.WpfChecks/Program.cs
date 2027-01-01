using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using SentinelPath.Core;
using SentinelPath.Wpf;

namespace SentinelPath.WpfChecks;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        var app = new App();
        app.InitializeComponent();
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        var directory = Directory.CreateTempSubdirectory("sentinel-wpf-");
        try
        {
            var session = new DesktopSession(Path.Combine(directory.FullName, "users.txt"));
            var window = new MainWindow(session, false);
            Verify(window, session);
            window.Close();
        }
        finally
        {
            directory.Delete(true);
        }
    }

    private static void Verify(MainWindow window, DesktopSession session)
    {
        var password = Guid.NewGuid().ToString();
        window.Login.Text = "owner";
        window.Secret.Password = window.Repeat.Password = password;
        Click(window.Submit);
        Check(session.IsAdmin, "Первичная настройка");
        Click(window.AccountsTab);
        var users = window.AccountsPane;
        Check(users.Rows.Items.Count == 1, "Таблица пользователей");
        Click(users.AddButton);
        var editor = users.Editor;
        editor.Login.Text = "reader";
        editor.Secret.Password = password;
        editor.Admin.IsChecked = true;
        Check(editor.Restrictions.Visibility == Visibility.Collapsed, "Ограничения администратора скрыты");
        editor.Admin.IsChecked = false;
        editor.Forbidden.Text = "Архив";
        Click(editor.SaveButton);
        Check(users.Rows.Items.Count == 2, "Сохранение пользователя");
        users.Filter.Text = "READ";
        Check(users.Rows.Items.Count == 1, "Поиск по логину");
        users.Filter.Clear();
        Check(users.Rows.Items.Count == 2, "Сброс поиска");

        var surface = window.Surface;
        surface.Measure(new Size(920, 560));
        surface.Arrange(new Rect(0, 0, 920, 560));
        surface.UpdateLayout();
        var logout = window.Logout;
        Check(logout.ActualWidth >= 175 && logout.ActualHeight >= 40 &&
            logout.TranslatePoint(new Point(0, logout.ActualHeight), surface).Y <= 560 &&
            logout.Foreground is SolidColorBrush brush && brush.Color == Color.FromRgb(190, 18, 60),
            "Контраст и размеры кнопки выхода в уменьшенном окне");
        Click(logout);
        Check(session.Login == "" && users.Rows.Items.Count == 0, "Завершение сеанса и очистка списка");

        window.Login.Text = "reader";
        window.Secret.Password = password;
        Click(window.Submit);
        Check(session.Login == "reader" && window.AccountsTab.Visibility == Visibility.Collapsed, "Права пользователя");
        Click(window.PasswordTab);
        window.Current.Password = password;
        password = Guid.NewGuid().ToString();
        window.NewPassword.Password = window.ConfirmPassword.Password = password;
        Click(window.UpdatePassword);
        Click(logout);
        window.Login.Text = "reader";
        window.Secret.Password = password;
        Click(window.Submit);
        Check(session.Login == "reader", "Вход после смены пароля");
        Click(logout);
    }

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static void Check(bool success, string name)
    {
        if (!success)
            throw new InvalidOperationException($"Проверка не пройдена — {name}");
        Console.WriteLine($"Пройдено — {name}");
    }
}
