using System;
using System.Windows;

namespace SentinelPath.Wpf;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            if (e.Args is ["--screenshots", var directory])
            {
                SentinelPath.Wpf.MainWindow.Screenshots.Write(directory);
                Shutdown();
                return;
            }

            new MainWindow().Show();
        }
        catch (Exception error)
        {
            if (e.Args.Length == 0)
            {
                MessageBox.Show(error.Message, "Не удалось запустить SentinelPath", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            else
            {
                Console.Error.WriteLine(error);
            }

            Shutdown(1);
        }
    }
}
