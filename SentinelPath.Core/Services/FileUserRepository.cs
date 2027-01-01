using System.Globalization;
using System.Text;
using MyAdminExplorer.Infrastructure;
using MyAdminExplorer.Models;

namespace MyAdminExplorer.Services;

public class FileUserRepository
{
    private static readonly string[] DateFormats = ["yyyy-MM-dd", "MM/dd/yyyy HH:mm:ss", "MM/dd/yyyy"];
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private readonly string _filePath;

    public FileUserRepository() : this(AppPaths.UsersFilePath)
    {
    }

    public FileUserRepository(string filePath)
    {
        _filePath = Path.GetFullPath(filePath);
    }

    public IReadOnlyList<User> LoadAll()
    {
        try
        {
            using var file = new FileStream(_filePath, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            using var reader = new StreamReader(file, Utf8);
            var users = new List<User>();
            var logins = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int number = 0;
            while (reader.ReadLine() is { } line)
            {
                number++;
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
                {
                    continue;
                }

                var user = TryParseLine(line);
                if (user == null || !logins.Add(user.Login))
                {
                    throw new InvalidDataException($"Ошибка в строке {number} файла users.txt. Проверьте поля и уникальность логина.");
                }

                users.Add(user);
            }

            if (users.Count == 0)
            {
                throw new InvalidDataException("В users.txt нет учётных записей. Восстановите резервную копию.");
            }

            return users;
        }
        catch (IOException ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return [];
        }
        catch (DecoderFallbackException ex)
        {
            throw new InvalidDataException("Проверьте кодировку users.txt. Ожидается UTF-8.", ex);
        }
    }

    public User FindByLogin(string login) => LoadAll().FirstOrDefault(user =>
        string.Equals(user.Login, login, StringComparison.OrdinalIgnoreCase));

    public void SaveAll(IEnumerable<User> users)
    {
        var directory = Path.GetDirectoryName(_filePath)!;
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory, Path.GetRandomFileName());
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        var stream = new FileStream(temporary, options);
        try
        {
            using (stream)
            {
                using (var writer = new StreamWriter(stream, Utf8, leaveOpen: true))
                {
                    WriteUsers(users, writer);
                }

                stream.Flush(flushToDisk: true);
            }

            File.Move(temporary, _filePath, overwrite: true);
        }
        catch
        {
            File.Delete(temporary);
            throw;
        }
    }

    private static void WriteUsers(IEnumerable<User> users, TextWriter writer)
    {
        var logins = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var user in users)
        {
            if (!logins.Add(user.Login))
            {
                throw new InvalidDataException("Логины пользователей должны быть уникальными.");
            }

            writer.WriteLine(Serialize(user));
        }

        if (logins.Count == 0)
        {
            throw new InvalidDataException("Нельзя сохранить пустой список пользователей.");
        }
    }

    public void UpdatePassword(string login, string passwordHash, byte role, User sourceUser = null)
    {
        var users = LoadAll();
        var user = users.FirstOrDefault(item => string.Equals(item.Login, login, StringComparison.OrdinalIgnoreCase));
        if (user == null || user.Role != role)
        {
            throw new InvalidOperationException("Учётная запись изменена или удалена. Войдите заново.");
        }

        user.Password = passwordHash;
        SaveAll(users);
    }

    public static User TryParseLine(string line)
    {
        var fields = line?.Split('|');
        bool everyDay = false;
        if (fields is not { Length: 9 or 10 } || !ValidLogin(fields[0]) || !ValidField(fields[1]) ||
            !byte.TryParse(fields[2], out var role) || role > 1 ||
            !bool.TryParse(fields[3], out var even) ||
            !TryDate(fields[4], out var from) || !TryDate(fields[5], out var to) ||
            !TryHour(fields[6], out var start) || !TryHour(fields[7], out var end) ||
            fields.Length == 10 && !bool.TryParse(fields[9], out everyDay))
        {
            return null;
        }

        return new User
        {
            Login = fields[0], Password = fields[1], Role = role, Even = even, EveryDay = everyDay,
            From = from.Date, To = to.Date, FromTime = start, ToTime = end,
            ForbiddenList = [.. fields[8].Split('?', StringSplitOptions.RemoveEmptyEntries)]
        };
    }

    private static bool TryDate(string value, out DateTime date) =>
        DateTime.TryParseExact(value, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private static bool TryHour(string value, out int hour) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out hour) && hour is >= 0 and <= 24;

    private static bool ValidField(string value) =>
        !string.IsNullOrWhiteSpace(value) && !value.Contains('|') && !value.Any(char.IsControl);

    private static bool ValidLogin(string login) => ValidField(login) && !login.StartsWith('#');

    public static string Serialize(User user)
    {
        if (!ValidLogin(user.Login) || !ValidField(user.Password) || user.Role > 1 ||
            user.FromTime is < 0 or > 24 || user.ToTime is < 0 or > 24 ||
            user.ForbiddenList?.Any(path => !ValidField(path) || path.Contains('?')) == true)
        {
            throw new InvalidDataException("Проверьте поля учётной записи и запрещённые пути.");
        }

        var forbidden = string.Join('?', user.ForbiddenList ?? []);
        return FormattableString.Invariant($"{user.Login}|{user.Password}|{user.Role}|{user.Even}|{user.From:yyyy-MM-dd}|{user.To:yyyy-MM-dd}|{user.FromTime}|{user.ToTime}|{forbidden}|{user.EveryDay}");
    }
}
