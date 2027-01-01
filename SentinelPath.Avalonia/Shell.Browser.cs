using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using SentinelPath.Core;
using static SentinelPath.Desktop.Ui;

namespace SentinelPath.Desktop;

internal sealed partial class Shell
{
    private CancellationTokenSource? _loading;

    private async void Navigate(string path)
    {
        var up = Tool(Up, "На уровень выше", () => Guard(() => Navigate(Directory.GetParent(path)?.FullName ?? "")));
        up.IsEnabled = path.Length > 0;
        var address = new TextBox { Text = path, PlaceholderText = "Диски", InnerLeftContent = Leading(Folder) };
        var filter = new TextBox { PlaceholderText = "Поиск в папке", InnerLeftContent = Leading(Search), Width = 232 };
        void Go() => Navigate(address.Text ?? "");
        address.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) Go(); };
        var toolbar = GridOf("Auto,12,*,10,Auto", "*",
            Row(7, Tool(Drive, "Все диски", () => Navigate("")), up, Tool(Refresh, "Обновить", () => Navigate(path))),
            new Border(), address, new Border(), ActionButton("Перейти", Go, "primary"));
        var pane = new ContentControl { Content = Label("Загрузка…", 15, Muted), HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var body = GridOf("*", "Auto,20,*", toolbar, new Border(), Card(pane));
        Page("Проводник", "", body, "files", filter);
        var revision = _revision;
        using var source = _loading = new CancellationTokenSource();
        try
        {
            var entries = _demo ? DemoEntries(path) : await Session.BrowseAsync(path, source.Token);
            if (revision != _revision) return;
            _path = path;
            pane.Content = Browser(entries, filter);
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

    private const string FileColumns = "*,148,100";

    private Grid Browser(IReadOnlyList<Entry> entries, TextBox filter)
    {
        var header = TableHeader(FileColumns, "Название", "Тип", "Размер");
        var list = new ListBox
        {
            Background = Brushes.White, BorderThickness = new(0), Padding = new(0),
            ItemTemplate = new FuncDataTemplate<Entry>((entry, _) => EntryView(entry))
        };
        list.Classes.Add("files");
        list.KeyDown += (_, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter && list.SelectedItem is Entry { IsDirectory: true } item)
            {
                e.Handled = true;
                Navigate(item.Path);
            }
        };
        var empty = Label("", 16, Muted);
        empty.HorizontalAlignment = HorizontalAlignment.Center;
        var count = Label("", 13, Muted);
        var selected = Label("", 13, Active, true);
        list.SelectionChanged += (_, _) => selected.Text = list.SelectedItem == null ? "" : "Выбрано  ·  1";
        void Filter()
        {
            var results = string.IsNullOrEmpty(filter.Text) ? entries :
                entries.Where(x => x.Name.Contains(filter.Text, StringComparison.OrdinalIgnoreCase)).ToArray();
            list.ItemsSource = results;
            count.Text = $"Объектов  ·  {results.Count}";
            empty.Text = entries.Count == 0 ? "Папка пуста" : "Ничего не найдено";
            empty.IsVisible = results.Count == 0;
        }
        filter.TextChanged += (_, _) => Filter();
        Filter();
        if (_demo) list.SelectedIndex = 2;
        var footer = new Border
        {
            Child = GridOf("*,Auto", "*", count, selected), BorderThickness = new(0, 1, 0, 0),
            BorderBrush = Brush.Parse(Line), Padding = new(20, 0), Background = Brush.Parse("#FAFBFD")
        };
        return GridOf("*", "Auto,*,42", header, new Panel { Children = { list, empty } }, footer);
    }

    private Control EntryView(Entry item)
    {
        var (icon, type) = FileIcon(item);
        var name = GridOf("28,12,*", "*", icon, new Border(), CompactLabel(item.Name));
        var row = GridOf(FileColumns, "*", name, Label(type, 14, Muted), Label(SizeText(item.Size), 14, Muted));
        var hitArea = new Border { Background = Brushes.Transparent, Child = row, Height = 55, Padding = new(20, 0) };
        if (item.IsDirectory)
            hitArea.DoubleTapped += (_, _) => Navigate(item.Path);
        return hitArea;
    }

    private static (Control, string) FileIcon(Entry item)
    {
        if (item.IsDirectory)
        {
            var layers = new Panel { Width = 26, Height = 24, VerticalAlignment = VerticalAlignment.Center };
            var tab = Glyph("M1 4Q1 2 4 2H10L13 5H23Q26 5 26 8V19Q26 22 23 22H4Q1 22 1 19Z", "#3776EA", 26);
            var folder = Box(new Border(), "#62A7FF", 0, 3);
            folder.Background = WelcomeArt.Gradient("#82C4FF", "#438AFF");
            folder.Margin = new Thickness(0, 8, 0, 2);
            layers.Children.Add(tab);
            layers.Children.Add(folder);
            return (layers, "Папка");
        }
        var (color, type) = Path.GetExtension(item.Name).ToLowerInvariant() switch
        {
            ".pdf" => ("#EA5366", "Документ PDF"),
            ".xls" or ".xlsx" or ".csv" => ("#12A579", "Таблица"),
            ".doc" or ".docx" or ".rtf" => ("#3776EA", "Документ"),
            ".jpg" or ".jpeg" or ".png" or ".svg" => ("#9464E4", "Изображение"),
            ".zip" or ".7z" or ".rar" => ("#DD860C", "Архив"),
            _ => ("#7787A8", "Файл")
        };
        return (Glyph("M5 1H14L21 8V21Q21 23 19 23H5Q3 23 3 21V3Q3 1 5 1Z M13 3V9H19Z M7 12V14H17V12Z M7 16V18H14V16Z", color, 23), type);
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
