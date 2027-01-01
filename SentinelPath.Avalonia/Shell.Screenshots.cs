using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using SentinelPath.Core;

namespace SentinelPath.Desktop;

internal sealed partial class Shell
{
    private static IReadOnlyList<Account> DemoAccounts() => Preview.PreviewData.DemoAccounts();
    private static IReadOnlyList<Entry> DemoEntries(string path) => Preview.PreviewData.DemoEntries(path);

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
        Navigate(OperatingSystem.IsWindows() ? Preview.PreviewData.Folder : "/home/anna/Студия");
        await Save("explorer");
        Accounts();
        await Save("users");
        Edit(DemoAccounts()[1]);
        await Save("access");
        ChangePassword();
        await Save("password");
        Security();
        await Save("security");
        Close();
    }
}
