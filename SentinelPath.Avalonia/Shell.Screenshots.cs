using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using SentinelPath.Core;

namespace SentinelPath.Desktop;

internal sealed partial class Shell
{
    private static IReadOnlyList<Account> DemoAccounts()
    {
        var from = new DateTime(2027, 1, 1);
        var to = new DateTime(2027, 12, 31);
        return [
            new("anna", true, from, to, 0, 24, 0, []),
            new("design", false, from, to, 9, 18, 1, ["Архив", "Сметы"]),
            new("editor", false, from, to, 8, 20, 0, ["Сметы"]),
            new("guest", false, from, to, 10, 16, 2, ["Архив", "Сметы", "Проекты"])
        ];
    }

    private static IReadOnlyList<Entry> DemoEntries(string path) =>
    [
        new("Архив", path, true, null), new("Документы", path, true, null),
        new("Макеты", path, true, null), new("Проекты", path, true, null),
        new("Сметы", path, true, null), new("Каталог.pdf", path, false, 2658422),
        new("Обложка.png", path, false, 903824), new("План работ.xlsx", path, false, 42007)
    ];

    private async Task CaptureAsync(string output)
    {
        Directory.CreateDirectory(output);
        async Task Save(string page)
        {
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            var root = (Control)Content!;
            root.UpdateLayout();
            using var image = new RenderTargetBitmap(new PixelSize((int)root.Bounds.Width, (int)root.Bounds.Height));
            image.Render(root);
            image.Save(Path.Combine(output, $"avalonia-{page}.png"), PngBitmapEncoderOptions.Default);
        }
        await Save("login");
        Navigate(OperatingSystem.IsWindows() ? @"D:\Студия" : "/home/anna/Студия");
        await Save("explorer");
        Accounts();
        await Save("users");
        Edit(DemoAccounts()[1]);
        await Save("access");
        ChangePassword();
        await Save("password");
        Close();
    }
}
