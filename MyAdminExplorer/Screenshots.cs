using System;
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
            window.Login.Text = "admin";
            Capture(window.Surface, directory, "login");

            window.ShowNavigation("admin", true);
            window.ShowPane(window.ExplorerPane, window.ExplorerTab);
            const string folder = @"C:\Проекты\Мастерская";
            string[] names = ["Архив", "Документы", "Исследования", "Макеты", "Материалы", "Фотографии",
                "Бюджет.xlsx", "Инструкция.pdf", "Обзор проекта.pptx", "План работ.docx"];
            long?[] sizes = [null, null, null, null, null, null, 15900, 47652, 8527600, 48399];
            window.ListFiles(folder, Array.ConvertAll(names, name =>
            {
                var size = sizes[Array.IndexOf(names, name)];
                return new Entry(name, Path.Combine(folder, name), !size.HasValue, size);
            }));
            window.Files.SelectedIndex = 1;
            Capture(window.Surface, directory, "explorer");

            window.ShowPane(window.AccountsPane, window.AccountsTab);
            var example = new Account("anna", false, new DateTime(2027, 1, 1), new DateTime(2027, 12, 31),
                9, 18, 0, [@"C:\Проекты\Финансы", "Архив"]);
            window.ListUsers([example with { Login = "admin", IsAdmin = true, Forbidden = [] },
                example, example with { Login = "ivan" }, example with { Login = "maria" }]);
            Capture(window.Surface, directory, "users");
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
