using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using SentinelPath.Core;
using static SentinelPath.Desktop.Ui;

namespace SentinelPath.Desktop;

internal sealed partial class Shell
{
    private void Security() => Guard(() =>
    {
        var backups = _demo ? SecurityPresentation.SampleBackups : Session.Backups();
        var audit = _demo ? SecurityPresentation.SampleAudit() : Session.Audit();

        var create = ActionButton(Row(9, Stroke(Plus, "White", 20), Label("Создать копию", 14, "White", true)),
            () => Guard(() =>
            {
                Session.CreateBackup();
                Security();
                if (!_status.IsVisible) Notify("Зашифрованная копия создана.", false);
            }), "primary");
        create.Height = 42;
        AutomationProperties.SetName(create, "Создать копию");

        var backup = Stack(6, Label("Резервные копии", 18, Ink, true), Label(SecurityPresentation.BackupHint, 14, Muted));
        if (backups.Count > 0)
        {
            var copies = new ComboBox
            {
                ItemsSource = backups, SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch
            };
            AutomationProperties.SetName(copies, "Резервная копия");
            var restore = ActionButton("Восстановить…", () =>
            {
                if (copies.SelectedItem is string name) ConfirmRestore(name);
            });
            backup.Children.Add(new Border
            {
                Margin = new Thickness(0, 12, 0, 0),
                Child = GridOf("*,12,Auto", "Auto", copies, new Border(), restore)
            });
        }
        else backup.Children.Add(Label("Копий пока нет.", 14, Muted));

        var body = GridOf("*", "Auto,22,*", Card(backup, 22), new Border(), AuditCard(audit));
        Page("Безопасность", "", body, "security", create);
    });

    private Border AuditCard(IReadOnlyList<AuditEntry> audit)
    {
        const string columns = "156,3*,6*,7*";
        var heading = GridOf("*,Auto", "Auto", Label("Журнал событий", 18, Ink, true),
            Tool(Refresh, "Обновить", Security));
        heading.Margin = new Thickness(20, 12, 15, 12);
        var header = TableHeader(columns, "Дата и время", "Кто", "Действие", "Объект");

        var rows = Stack(0);
        foreach (var entry in audit)
        {
            var cells = GridOf(columns, "*", Label(SecurityPresentation.LocalTime(entry), 14, Muted),
                CompactLabel(entry.Actor), CompactLabel(entry.Action, bold: false), CompactLabel(SecurityPresentation.Target(entry), bold: false));
            foreach (var cell in cells.Children) cell.Margin = new Thickness(0, 0, 10, 0);
            rows.Children.Add(new Border
            {
                Child = cells, Height = 52, Padding = new Thickness(20, 0),
                BorderBrush = Brush.Parse(Line), BorderThickness = new Thickness(0, 0, 0, 1)
            });
        }
        var empty = Label("Событий пока нет.", 14, Muted);
        empty.HorizontalAlignment = HorizontalAlignment.Center;
        return Card(GridOf("*", "Auto,Auto,*", heading, header,
            audit.Count == 0 ? empty : new ScrollViewer { Content = rows }));
    }

    private void ConfirmRestore(string name)
    {
        var secret = Password();
        var confirm = ActionButton("Восстановить и выйти", () => Guard(() =>
        {
            try { Session.RestoreBackup(name, secret.Text ?? ""); }
            finally { secret.Text = ""; }
            ShowLogin();
            Notify("Профиль восстановлен. Войдите заново.", false);
        }), "danger");
        var form = Stack(18, Label(name, 14, Ink, true), Label(SecurityPresentation.RestoreHint, 14, Muted),
            Field("Текущий пароль", secret), Row(12, confirm, ActionButton("Отмена", Security)));
        var card = Card(form, 24);
        card.MaxWidth = 550;
        card.HorizontalAlignment = HorizontalAlignment.Left;
        card.VerticalAlignment = VerticalAlignment.Top;
        Page("Восстановление профиля", "", new ScrollViewer { Content = card }, "security");
        secret.Focus();
    }
}
