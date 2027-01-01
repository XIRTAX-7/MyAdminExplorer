using SentinelPath.Preview;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SentinelPath.Core;

namespace SentinelPath.Wpf;

public partial class MainWindow
{
    internal static class Screenshots
    {
        public static void Write(string directory)
        {
            Directory.CreateDirectory(directory);
            var window = new MainWindow(new DesktopSession(Path.Combine(directory, "preview.txt")), true);
            Capture(window.Surface, directory, "login");

            window.ShowNavigation(PreviewData.Login, true);
            window.ShowPane(window.ExplorerPane, window.ExplorerTab);
            window.ListFiles(PreviewData.Folder, PreviewData.DemoEntries(PreviewData.Folder));
            window.Files.SelectedIndex = 2;
            Capture(window.Surface, directory, "explorer");

            var users = PreviewData.DemoAccounts();
            window.ShowPane(window.AccountsPane, window.AccountsTab);
            window.AccountsPane.ShowUsers(window._session, users, PreviewData.Login);
            Capture(window.Surface, directory, "users");
            window.AccountsPane.Edit(users[1]);
            Capture(window.Surface, directory, "access");
            window.ShowPane(window.PasswordPane, window.PasswordTab);
            Capture(window.Surface, directory, "password");
            window.ShowPane(window.SecurityPane, window.SecurityTab);
            window.SecurityPane.Fill(SecurityPresentation.SampleBackups, SecurityPresentation.SampleAudit());
            Capture(window.Surface, directory, "security");
        }

        private static void Capture(FrameworkElement surface, string directory, string page)
        {
            const int width = 1160;
            const int height = 760;
            surface.Measure(new Size(width, height));
            surface.Arrange(new Rect(0, 0, width, height));
            surface.UpdateLayout();
            var image = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            image.Render(surface);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using var output = File.Create(Path.Combine(directory, $"wpf-{page}.png"));
            encoder.Save(output);
        }
    }
}
