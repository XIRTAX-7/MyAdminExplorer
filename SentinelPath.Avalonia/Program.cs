using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace SentinelPath.Desktop;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args) =>
        AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont()
            .StartWithClassicDesktopLifetime(args);
}

public sealed partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var output = desktop.Args is ["--screenshots", var folder] ? folder : null;
            desktop.MainWindow = new Shell(output);
        }
        base.OnFrameworkInitializationCompleted();
    }
}
