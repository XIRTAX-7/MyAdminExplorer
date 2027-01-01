using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;

using Avalonia.Media;
using SentinelPath.Core;
using static SentinelPath.Desktop.Ui;

namespace SentinelPath.Desktop;

internal sealed partial class Shell
{
    private CancellationTokenSource? _loading;

    private async void Navigate(string path)
    {
        var up = ActionButton("↑  Выше", () => Guard(() => Navigate(Directory.GetParent(path)?.FullName ?? "")));
        up.IsEnabled = path.Length > 0;
        var address = new TextBox { Text = path, PlaceholderText = "Диски и тома" };
        void Go() => Navigate(address.Text ?? "");
        address.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) Go(); };
        var toolbar = GridOf("Auto,10,Auto,10,*,10,Auto", "*", ActionButton("Диски", () => Navigate("")),
            new Border(), up, new Border(), address, new Border(), ActionButton("Перейти", Go, "primary"));
        var pane = new ContentControl { Content = Label("Загрузка…", 15, Muted) };
        var body = GridOf("*", "Auto,18,*", toolbar, new Border(), Box(pane));
        Page("Проводник", "Только просмотр. Выберите папку, чтобы открыть её.", body, "files");
        var revision = _revision;
        using var source = _loading = new CancellationTokenSource();
        try
        {
            var entries = _demo ? DemoEntries(path) : await Session.BrowseAsync(path, source.Token);
            if (revision != _revision) return;
            _path = path;
            pane.Content = Browser(entries);
        }
        catch (Exception ex)
        {
            if (revision != _revision) return;
            pane.Content = ActionButton("Вернуться к дискам", () => Navigate(""));
            Notify(ex.Message);
        }
        finally
        {
            if (_loading == source) _loading = null;
        }
    }

    private Grid Browser(IReadOnlyList<Entry> entries)
    {
        var filter = new TextBox { PlaceholderText = "Поиск в текущей папке", Width = 245 };
        var count = Label($"Объектов  ·  {entries.Count}", 14, Muted, true);
        var tools = GridOf("*,Auto", "*", count, filter);
        var header = GridOf("*,120,104,24", "*", Label("Название", 13, Muted, true),
            Label("Тип", 13, Muted, true), Label("Размер", 13, Muted, true));
        header.Margin = new Thickness(12, 0);
        var list = new ListBox
        {
            Background = Brushes.White, ItemsSource = entries, BorderThickness = new(0),
            ItemTemplate = new FuncDataTemplate<Entry>((entry, _) => EntryView(entry))
        };
        list.KeyDown += (_, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter && list.SelectedItem is Entry { IsDirectory: true } item)
            {
                e.Handled = true;
                Navigate(item.Path);
            }
        };
        var empty = Label("Здесь пока пусто", 16, Muted);
        empty.IsVisible = entries.Count == 0;
        filter.TextChanged += (_, _) =>
        {
            var results = entries.Where(x => x.Name.Contains(filter.Text ?? "", StringComparison.OrdinalIgnoreCase)).ToArray();
            list.ItemsSource = results;
            count.Text = $"Объектов  ·  {results.Length}";
            empty.Text = "Ничего не найдено";
            empty.IsVisible = results.Length == 0;
        };
        return GridOf("*", "Auto,26,Auto,10,*", tools, new Border(), header, new Border(),
            new Panel { Children = { list, empty } });
    }

    private Control EntryView(Entry item)
    {
        var name = Label(item.Name, 15, Ink, true);
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        name.TextWrapping = TextWrapping.NoWrap;
        ToolTip.SetTip(name, item.Name);
        var icon = item.IsDirectory ? Icon(Folder, Sea, 21) : Icon(Ui.File, "#7591AE", 19);
        var row = GridOf("32,*,120,104,24", "*", icon, name,
            Label(item.IsDirectory ? "Папка" : "Файл", 14, Muted),
            Label(SizeText(item.Size), 14, Muted), Label(item.IsDirectory ? "›" : "", 20, Sea));
        row.Margin = new Thickness(0, 6);
        if (item.IsDirectory)
        {
            row.Tapped += (_, _) => Navigate(item.Path);
            row.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand);
        }
        return row;
    }

    private static string SizeText(long? size) => size switch
    {
        null => "—",
        >= 1073741824 => $"{size / 1073741824d:0.#} ГБ",
        >= 1048576 => $"{size / 1048576d:0.#} МБ",
        >= 1024 => $"{size / 1024d:0.#} КБ",
        _ => $"{size} Б"
    };
}
