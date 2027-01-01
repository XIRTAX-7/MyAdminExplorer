using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MyAdminExplorer.Models;

namespace SentinelPath.Core.Storage;

internal sealed class ProfileStore(string path, byte[] key)
{
    private readonly string _path = Path.GetFullPath(path);

    internal void Initialize(IReadOnlyList<User> users, AuditEntry entry) =>
        CreateFile(_path, temp => Run(temp, db => ReplaceUsers(db, users, entry), initialize: true));

    internal IReadOnlyList<User> LoadAll() =>
        Run(_path, db => db.Users.AsNoTracking().ToList());

    internal void SaveAll(IReadOnlyList<User> users, AuditEntry entry) =>
        Run(_path, db => ReplaceUsers(db, users, entry));

    internal void Log(AuditEntry entry) => Run(_path, db => AppendEvent(db, entry));

    internal IReadOnlyList<AuditEntry> Audit() =>
        Run(_path, db => db.Events.OrderByDescending(row => row.Id).Take(200)
            .Select(row => new AuditEntry(row.Timestamp, row.Actor, row.Action, row.Target)).ToList());

    internal void CheckIntegrity() => Run(_path, db =>
    {
        using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = "PRAGMA integrity_check";
        if (command.ExecuteScalar() as string != "ok")
            throw new InvalidDataException("Проверка целостности базы не пройдена.");
        return true;
    });

    internal void Backup(string destination) =>
        CreateFile(Path.GetFullPath(destination), temp => Run(_path, db =>
        {
            // DELETE journaling + BEGIN IMMEDIATE keeps all committed pages in one stable file.
            using var transaction = db.Database.BeginTransaction();
            using var source = File.Open(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var output = File.Open(temp, FileMode.Open, FileAccess.Write, FileShare.None);
            source.CopyTo(output);
            output.Flush(flushToDisk: true);
            return output.Length;
        }));

    private static int ReplaceUsers(ProfileDb db, IReadOnlyList<User> users, AuditEntry entry)
    {
        using var transaction = db.Database.BeginTransaction();
        db.Users.ExecuteDelete();
        db.Users.AddRange(users);
        var changed = AppendEvent(db, entry);
        transaction.Commit();
        return changed;
    }

    private static int AppendEvent(ProfileDb db, AuditEntry entry)
    {
        db.Events.Add(new AuditRow
        {
            Timestamp = entry.Timestamp,
            Actor = entry.Actor,
            Action = entry.Action,
            Target = entry.Target
        });
        return db.SaveChanges();
    }

    private T Run<T>(string file, Func<ProfileDb, T> operation, bool initialize = false)
    {
        if (key is not { Length: 32 })
            throw new InvalidDataException("Неверный ключ базы данных.");
        if (!initialize && new FileInfo(file) is not { Exists: true, Length: > 0 })
            throw new InvalidDataException("База данных профиля отсутствует или пуста.");

        try
        {
            using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = file,
                Mode = SqliteOpenMode.ReadWrite,
                Pooling = false,
                DefaultTimeout = 5
            }.ToString());
            connection.Open();
            using var command = connection.CreateCommand();
            // SQLCipher raw key syntax accepts exactly 64 hex digits from a random 256-bit key.
            command.CommandText = $"PRAGMA key = \"x'{Convert.ToHexString(key)}'\"";
            command.ExecuteNonQuery();
            command.CommandText = "PRAGMA cipher_version";
            if (command.ExecuteScalar() is not string { Length: > 0 })
                throw new InvalidDataException("SQLCipher недоступен. Работа без шифрования запрещена.");

            using var db = new ProfileDb(new DbContextOptionsBuilder<ProfileDb>().UseSqlite(connection).Options);
            var applied = db.Database.GetAppliedMigrations().ToArray();
            var known = db.Database.GetMigrations().ToArray();
            if ((!initialize && applied.Length == 0) || !known.Take(applied.Length).SequenceEqual(applied))
                throw new InvalidDataException("Неизвестная версия базы данных профиля.");
            if (applied.Length < known.Length)
                db.Database.Migrate();

            command.CommandText = "PRAGMA journal_mode = DELETE";
            if (!string.Equals(command.ExecuteScalar() as string, "delete", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Не удалось установить режим журнала базы данных.");
            return operation(db);
        }
        catch (Exception error) when (error is SqliteException or DbUpdateException or JsonException or FormatException)
        {
            throw new InvalidDataException("Не удалось обработать базу данных. Проверьте ключ и целостность профиля.", error);
        }
    }

    private static void CreateFile(string destination, Action<string> write)
    {
        var temp = Path.Combine(Path.GetDirectoryName(destination)!, Path.GetRandomFileName());
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        using (File.Open(temp, options)) { }
        try
        {
            write(temp);
            File.Move(temp, destination);
        }
        finally
        {
            File.Delete(temp);
        }
    }
}
