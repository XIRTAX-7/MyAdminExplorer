using Avalonia.Media;
using Avalonia;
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
        const string columns = "1.2*,146,1.8*,74,54";
        var rows = Stack(0);
        var filter = new TextBox { PlaceholderText = "Поиск по логину", InnerLeftContent = Leading(Search), Width = 218 };
        var empty = Label("Ничего не найдено", 15, Muted);
        empty.HorizontalAlignment = HorizontalAlignment.Center;
        empty.Margin = new Thickness(25);
        void Filter()
        {
            rows.Children.Clear();
            foreach (var user in users.Where(user => user.Login.Contains(filter.Text ?? "", StringComparison.OrdinalIgnoreCase)))
            {
                var self = string.Equals(user.Login, UserName, StringComparison.OrdinalIgnoreCase);
                var identity = GridOf("38,12,*", "*", Avatar(user.Login), new Border(), CompactLabel(user.Login, 15));
                identity.Margin = new Thickness(0, 0, 10, 0);
                var caption = Label(user.IsAdmin ? "Администратор" : "Пользователь", 12,
                    user.IsAdmin ? Active : "#047459", true);
                var role = Box(caption, user.IsAdmin ? "#EDEBFF" : "#E0F7EF", 0, 16);
                role.VerticalAlignment = VerticalAlignment.Center;
                role.HorizontalAlignment = HorizontalAlignment.Left;
                role.Padding = new Thickness(10, 6);
                var policy = Stack(5, Label(user.IsAdmin ? "Без ограничений" : Days[user.Parity], 14, Ink, true));
                if (!user.IsAdmin)
                    policy.Children.Add(Label($"{user.From:dd.MM.yy} {user.FromTime:00}:00 — {user.To:dd.MM.yy} {user.ToTime:00}:00", 12, Muted));
                policy.VerticalAlignment = VerticalAlignment.Center;
                policy.Margin = new Thickness(0, 0, 8, 0);
                var blocks = Label(user.IsAdmin ? "—" : user.Forbidden.Length.ToString(), 14, Muted);
                Control action = self ? Label("Это вы", 13, Muted) : Tool(EditPen, $"Изменить {user.Login}", () => Edit(user));
                action.VerticalAlignment = VerticalAlignment.Center;
                action.HorizontalAlignment = HorizontalAlignment.Right;
                var row = new Border
                {
                    Child = GridOf(columns, "*", identity, role, policy, blocks, action),
                    Padding = new Thickness(20, 14), MinHeight = 78, BorderThickness = new Thickness(0, 0, 0, 1),
                    BorderBrush = Brush.Parse(Line)
                };
                row.Classes.Add("account");
                rows.Children.Add(row);
            }
            empty.IsVisible = rows.Children.Count == 0;
            rows.Children.Add(empty);
        }
        filter.TextChanged += (_, _) => Filter();
        Filter();
        var header = TableHeader(columns, "Логин", "Роль", "Доступ", "Запреты", "");
        var table = Card(GridOf("*", "Auto,*", header, new ScrollViewer { Content = rows }));
        table.VerticalAlignment = VerticalAlignment.Top;
        var add = ActionButton(Row(8, Stroke(Plus, "White"), Label("Добавить", 14, "White", true)), () => Edit(null), "primary");
        add.Height = 42;
        Page("Пользователи", "", table, "users", Row(12, filter, add));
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
            PlaceholderText = "Имя папки или абсолютный путь, по одному на строке", MinHeight = 86, VerticalContentAlignment = VerticalAlignment.Top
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
            GridOf("*,10,104,18,*,10,104", "Auto", Field("Начало", from), new Border(), Field("С", start), new Border(),
                Field("Окончание", to), new Border(), Field("До", end)),
            Field("Запрещённые папки", rules));
        var warning = Label("Администратор управляет пользователями и работает без ограничений по папкам и времени.", 14, Sea);
        var passwordHint = Label("", 13, Ink, true);
        void UpdateRole()
        {
            passwordHint.Text = SecurityPresentation.PasswordHint(user, admin.IsChecked == true);
            Avalonia.Automation.AutomationProperties.SetName(password, passwordHint.Text);
            restrictions.IsVisible = admin.IsChecked != true;
            warning.IsVisible = !restrictions.IsVisible;
        }
        admin.IsCheckedChanged += (_, _) => UpdateRole();
        UpdateRole();
        var form = Stack(16,
            GridOf("*,18,*", "Auto", Field("Логин", login), new Border(),
                Stack(7, passwordHint, password)),
            admin, warning, restrictions);
        form.Margin = new Thickness(0, 0, 12, 0);
        var editor = GridOf("*", "*,18,Auto", new ScrollViewer { Content = form }, new Border(), buttons);
        var card = Card(editor, 22);
        card.VerticalAlignment = VerticalAlignment.Top;
        Page(user == null ? "Новый пользователь" : "Настройка доступа",
            "Даты и часы задают один непрерывный период по местному времени.",
            card, "users");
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
