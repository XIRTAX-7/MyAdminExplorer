namespace MyAdminExplorer.Infrastructure;

public static class AppPaths
{
    public static string ApplicationDirectory => AppContext.BaseDirectory;

    public static string UsersFilePath
    {
        get
        {
            var profile = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            if (!Path.IsPathFullyQualified(profile))
            {
                throw new IOException("Не удалось определить каталог профиля пользователя.");
            }

            return Path.Combine(profile, "SentinelPath", "users.txt");
        }
    }

    public static string SampleUsersFilePath => Path.Combine(ApplicationDirectory, "samples", "users.txt.example");

    public static void EnsureUsersFile()
    {
        if (!File.Exists(UsersFilePath))
        {
            throw new FileNotFoundException("Сначала создайте профиль администратора или перенесите users.txt.", UsersFilePath);
        }
    }
}
