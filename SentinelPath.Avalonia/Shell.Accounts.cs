using Avalonia.Controls;
using Avalonia.Layout;
using SentinelPath.Core;
using static SentinelPath.Desktop.Ui;

namespace SentinelPath.Desktop;

internal sealed partial class Shell
{
    private static readonly string[] Days = ["Все дни", "Нечётные дни", "Чётные дни"];

    private void Accounts(string? message = null) => Guard(() =>
    {
        var users = _demo ? DemoAccounts() : Session.Users();
        var rows = Stack(10);
        foreach (var user in users)
        {
            var self = string.Equals(user.Login, UserName, StringComparison.OrdinalIgnoreCase);
            var name = Stack(3, Label(user.Login, 17, Ink, true),
                Label(user.IsAdmin ? "Администратор" : "Пользователь", 13, Muted));
            var policy = user.IsAdmin ? Stack(4, Label("Без ограничений", 14, Sea, true)) : Stack(4, Label(Days[user.Parity], 14, Sea, true),
                Label($"{user.From:dd.MM.yyyy} {user.FromTime:00}:00 — {user.To:dd.MM.yyyy} {user.ToTime:00}:00", 13, Muted),
                Label($"Запретов на папки   ·   {user.Forbidden.Length}", 13, Muted));
            Control button = self ? Label("Ваш профиль", 14, Muted, true) : ActionButton("Изменить", () => Edit(user));
            button.VerticalAlignment = VerticalAlignment.Center;
            name.VerticalAlignment = VerticalAlignment.Center;
            var symbol = Box(Icon(People, Sea, 20), "#DDF6F1", 12, 12);
            symbol.VerticalAlignment = VerticalAlignment.Center;
            rows.Children.Add(Box(GridOf("Auto,14,*,2*,Auto", "*", symbol, new Border(), name, policy, button)));
        }
        Page("Пользователи", $"Учётных записей   ·   {users.Count}", new ScrollViewer { Content = rows }, "users",
            ActionButton("+  Добавить", () => Edit(null), "primary"));
        if (message != null) Notify(message, false);
    });

    private void Edit(Account? user)
    {
        var login = new TextBox { Text = user?.Login, IsReadOnly = user != null };
        var password = Password();
        var admin = new CheckBox { Content = "Администратор", IsChecked = user?.IsAdmin == true };
        var days = new ComboBox { ItemsSource = Days, SelectedIndex = user?.Parity ?? 0, HorizontalAlignment = HorizontalAlignment.Stretch };
        var from = new CalendarDatePicker { SelectedDate = user?.From ?? DateTime.Today };
        var to = new CalendarDatePicker { SelectedDate = user?.To ?? DateTime.Today.AddYears(1) };
        var start = Hours(0, user?.FromTime ?? 0);
        var end = Hours(1, user?.ToTime ?? 24);
        var rules = new TextBox
        {
            Text = string.Join(Environment.NewLine, user?.Forbidden ?? []), AcceptsReturn = true,
            PlaceholderText = "Имя папки или абсолютный путь, по одному на строке", MinHeight = 86
        };

        Account ReadAccount()
        {
            var name = login.Text?.Trim() ?? "";
            if (admin.IsChecked == true)
            {
                return user == null
                    ? new Account(name, true, DateTime.Today, DateTime.Today.AddYears(1), 0, 24, 0, [])
                    : user with { IsAdmin = true };
            }
            if (from.SelectedDate == null || to.SelectedDate == null)
                throw new ArgumentException("Укажите обе даты.");
            return new Account(name, false,
                from.SelectedDate.Value, to.SelectedDate.Value, start.SelectedIndex, end.SelectedIndex + 1,
                days.SelectedIndex, (rules.Text ?? "").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
        }

        void Save() => Guard(() =>
        {
            Session.Save(ReadAccount(), password.Text ?? "", user == null);
            Accounts("Изменения сохранены.");
        });

        var buttons = Row(12, ActionButton("Сохранить", Save, "primary"), ActionButton("Отмена", () => Accounts()));
        if (user != null) buttons.Children.Add(ActionButton("Удалить", () => ConfirmDelete(user), "danger"));
        var restrictions = Stack(20,
            Field("Дни месяца", days),
            GridOf("*,10,92,18,*,10,92", "Auto", Field("Начало", from), new Border(), Field("С", start), new Border(),
                Field("Окончание", to), new Border(), Field("До", end)),
            Field("Запрещённые папки", rules));
        var warning = Label("Администратор управляет пользователями и работает без ограничений по папкам и времени.", 14, Sea);
        void UpdateRole()
        {
            restrictions.IsVisible = admin.IsChecked != true;
            warning.IsVisible = !restrictions.IsVisible;
        }
        admin.IsCheckedChanged += (_, _) => UpdateRole();
        UpdateRole();
        var form = Stack(16,
            GridOf("*,18,*", "Auto", Field("Логин", login), new Border(),
                Field(user == null ? "Пароль от 8 символов" : "Новый пароль (необязательно)", password)),
            admin, warning, restrictions, buttons);
        Page(user == null ? "Новый пользователь" : "Настройка доступа",
            "Даты и часы задают один непрерывный период по местному времени.",
            new ScrollViewer { Content = Box(form, padding: 24) }, "users");
    }

    private static ComboBox Hours(int first, int initial) => new()
    {
        ItemsSource = Enumerable.Range(first, 24).Select(hour => $"{hour:00}:00").ToArray(),
        SelectedIndex = initial - first, HorizontalAlignment = HorizontalAlignment.Stretch
    };

    private void ConfirmDelete(Account user)
    {
        var buttons = Row(12, ActionButton("Удалить", () => Guard(() =>
        {
            Session.Delete(user.Login);
            Accounts("Учётная запись удалена.");
        }), "danger"), ActionButton("Отмена", () => Edit(user)));
        Page("Удалить пользователя?", "Это действие нельзя отменить.",
            Stack(24, Label(user.Login, 18, Ink, true), buttons), "users");
    }
}
