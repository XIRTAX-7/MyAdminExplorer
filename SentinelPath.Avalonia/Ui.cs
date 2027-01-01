using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace SentinelPath.Desktop;

internal static class Ui
{
    internal const string Ink = "#162E46", Muted = "#526880", Sea = "#08776D", Mint = "#60DFCA", Navy = "#122338";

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

    internal static TextBox Password() => new() { PasswordChar = '●' };

    internal static Button ActionButton(object label, Action action, string style = "")
    {
        var button = new Button { Content = label };
        if (style.Length > 0) button.Classes.Add(style);
        button.Click += (_, _) => action();
        return button;
    }

    internal static Control Icon(string path, string color, double size = 18) =>
        new PathIcon { Data = Geometry.Parse(path), Foreground = Brush.Parse(color), Width = size, Height = size };

    internal const string Shield = "M12 1L2 5V11Q2 19 12 23Q22 19 22 11V5Z M6 12L8 10L11 13L17 7L19 9L11 17Z";
    internal const string Folder = "M1 5Q1 3 3 3H9L12 6H21Q23 6 23 8V19Q23 21 21 21H3Q1 21 1 19Z";
    internal const string File = "M5 2H14L20 8V22H5Z M13 4V9H18Z M8 12V14H17V12Z M8 16V18H15V16Z";
    internal const string People = "M2 21V18Q2 13 10 13Q18 13 18 18V21Z M10 2A4.5 4.5 0 1 0 10.1 2Z M19 13Q23 14 23 18V21H20V18Q20 15 19 13 M16 3Q23 7 16 11Q18 7 16 3";
    internal const string Key = "M12 1A7 7 0 0 0 5 8V10H3V22H21V10H19V8A7 7 0 0 0 12 1 M8 10V8A4 4 0 0 1 16 8V10Z M11 14V18H13V14Z";
}
