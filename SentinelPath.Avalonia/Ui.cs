using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace SentinelPath.Desktop;

internal static class Ui
{
    internal const string Ink = "#18233A", Muted = "#52627B", Sea = "#047857", Indigo = "#4F46E5",
        Active = "#4338CA", Surface = "#F5F7FB", Line = "#E3E8F2";

    internal static TextBlock Label(string text, double size = 14, string color = Ink, bool bold = false) =>
        new()
        {
            Text = text, FontSize = size, Foreground = Brush.Parse(color),
            FontWeight = bold ? FontWeight.SemiBold : FontWeight.Normal,
            TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center
        };

    internal static StackPanel Stack(double spacing, params Control[] children)
    {
        var stack = new StackPanel { Spacing = spacing };
        stack.Children.AddRange(children);
        return stack;
    }

    internal static StackPanel Row(double spacing, params Control[] children)
    {
        var stack = Stack(spacing, children);
        stack.Orientation = Orientation.Horizontal;
        return stack;
    }

    internal static Grid GridOf(string columns, string rows, params Control[] children)
    {
        var grid = new Grid { ColumnDefinitions = new(columns), RowDefinitions = new(rows) };
        for (var i = 0; i < children.Length; i++)
        {
            Grid.SetColumn(children[i], i % grid.ColumnDefinitions.Count);
            Grid.SetRow(children[i], i / grid.ColumnDefinitions.Count);
            grid.Children.Add(children[i]);
        }
        return grid;
    }

    internal static Border Box(Control child, string background = "#FFFFFF", int padding = 18, int radius = 12) =>
        new() { Child = child, Background = Brush.Parse(background), Padding = new(padding), CornerRadius = new(radius) };

    internal static StackPanel Field(string label, Control input)
    {
        AutomationProperties.SetName(input, label);
        return Stack(7, Label(label, 13, Ink, true), input);
    }

    internal static TextBox Password() => new() { PasswordChar = '●', InnerLeftContent = Leading(Key) };

    internal static Button ActionButton(object label, Action action, string style = "")
    {
        var button = new Button { Content = label };
        button.Classes.Add("appButton");
        if (style.Length > 0) button.Classes.Add(style);
        button.Click += (_, _) => action();
        return button;
    }

    internal static Control Glyph(string path, string color, double size = 18) =>
        new PathIcon { Data = Geometry.Parse(path), Foreground = Brush.Parse(color), Width = size, Height = size };

    internal const string Shield = "M12 1L2 5V11Q2 19 12 23Q22 19 22 11V5Z M6 12L8 10L11 13L17 7L19 9L11 17Z";
    internal const string Folder = "M3 6 Q3 4 5 4 H10 L13 7 H20 Q22 7 22 9 V18 Q22 20 20 20 H5 Q3 20 3 18 Z M3 10 H22";
    internal const string People = "M2 20V18 Q2 14 8 14 H10 Q16 14 16 18 V20 M9 11 A4 4 0 1 1 9 3 A4 4 0 1 1 9 11 M16 3 Q22 7 16 11 M18 14 Q22 15 22 18V20";
    internal const string Person = "M4 21V19 Q4 14 12 14 Q20 14 20 19V21 M12 11 A4 4 0 1 1 12 3 A4 4 0 1 1 12 11";
    internal const string Key = "M7 10V8 A5 5 0 0 1 17 8V10 M6 10H18Q20 10 20 12V19Q20 21 18 21H6Q4 21 4 19V12Q4 10 6 10Z M12 15V17";
    internal const string Exit = "M10 3H5Q3 3 3 5V19Q3 21 5 21H10 M9 12H22 M17 7L22 12L17 17";
    internal const string Search = "M18 10.5 A7.5 7.5 0 1 1 3 10.5 A7.5 7.5 0 1 1 18 10.5 M16 16L22 22";
    internal const string Drive = "M2 14L5 5H19L22 14 M2 14H22V20H2Z M6 17H6.2 M10 17H10.2";
    internal const string EditPen = "M4 16L17 3Q18 2 19 3L21 5Q22 6 21 7L8 20L3 21Z M14 6L18 10";
    internal const string Plus = "M12 5V19 M5 12H19";
    internal const string Arrow = "M4 12H20 M14 6L20 12L14 18";
    internal const string Up = "M12 20V4 M5 11L12 4L19 11";
    internal const string Refresh = "M21 10 A9 9 0 1 0 20 16 M21 4V10H15";

    internal static Control Stroke(string path, string color = Muted, int size = 18) =>
        new Viewbox
        {
            Width = size, Height = size,
            Child = new Avalonia.Controls.Shapes.Path
            {
                Width = 24, Height = 24, Data = Geometry.Parse(path), Stroke = Brush.Parse(color),
                StrokeJoin = PenLineJoin.Round, StrokeLineCap = PenLineCap.Round, StrokeThickness = 1.9
            }
        };

    internal static Control Leading(string shape)
    {
        var icon = Stroke(shape, "#71809B", 19);
        icon.Margin = new Thickness(13, 0, 0, 0);
        return icon;
    }

    internal static Button Tool(string shape, string label, Action command)
    {
        var button = ActionButton(Stroke(shape, Muted, 20), command);
        button.Width = button.Height = 42;
        button.Padding = new(0);
        ToolTip.SetTip(button, label);
        AutomationProperties.SetName(button, label);
        return button;
    }

    internal static Border Card(Control child, int padding = 0)
    {
        var card = Box(child, padding: padding, radius: 15);
        card.BorderBrush = Brush.Parse(Line);
        card.BorderThickness = new(1);
        card.ClipToBounds = true;
        card.BoxShadow = BoxShadows.Parse("0 3 10 0 #060F234D");
        return card;
    }

    internal static Border Avatar(string name)
    {
        var letter = System.Globalization.StringInfo.GetNextTextElement(name).ToUpperInvariant();
        var (tint, color) = (name[0] % 5) switch
        {
            0 => ("#D9F8F3", "#07756A"),
            1 => ("#FFEBDB", "#9E4610"),
            2 => ("#E6E5FF", "#4338CA"),
            3 => ("#FCE6F4", "#A42C75"),
            _ => ("#DBEDFF", "#1B60C6")
        };
        var text = Label(letter, 15, color, true);
        text.HorizontalAlignment = HorizontalAlignment.Center;
        var avatar = Box(text, tint, 0, 19);
        avatar.Width = avatar.Height = 38;
        avatar.VerticalAlignment = VerticalAlignment.Center;
        return avatar;
    }

    internal static TextBlock CompactLabel(string value, double size = 14, bool bold = true)
    {
        var label = Label(value, size, Ink, bold);
        label.TextTrimming = TextTrimming.CharacterEllipsis;
        label.TextWrapping = TextWrapping.NoWrap;
        ToolTip.SetTip(label, value);
        return label;
    }

    internal static Border TableHeader(string columns, params string[] headers)
    {
        var titles = headers.Select(h => Label(h, 13, Muted, true)).ToArray();
        return new Border
        {
            Child = GridOf(columns, "*", titles), Height = 45, Padding = new(20, 0),
            Background = Brush.Parse("#F9FAFD"), BorderThickness = new(0, 0, 0, 1), BorderBrush = Brush.Parse(Line)
        };
    }
}
