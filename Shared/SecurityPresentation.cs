using System;
using System.Collections.Generic;
using System.Globalization;
using SentinelPath.Core;

namespace SentinelPath;

internal static class SecurityPresentation
{
    internal const string Migration =
        "Войдите как прежний администратор, чтобы перенести users.txt. Остальные администраторы станут пользователями. " +
        "Вы сможете вернуть им права вручную. После проверки переноса приложение сохранит зашифрованную копию и удалит users.txt.";
    internal const string BackupHint =
        "Копии зашифрованы. Для восстановления нужны та же учётная запись ОС и сохранённый ключ профиля.";
    internal const string RestoreHint =
        "Приложение сохранит текущий профиль в отдельной копии и заменит его выбранной версией. " +
        "Для входа понадобится пароль, который действовал на момент создания выбранной копии.";

    internal static string PasswordHint(Account? original, bool admin) =>
        original == null ? "Пароль от 8 символов" :
        admin && !original.IsAdmin ? "Новый пароль от 8 символов" : "Новый пароль (необязательно)";

    internal static string Target(AuditEntry entry) => string.IsNullOrEmpty(entry.Target) ? "—" : entry.Target;

    internal static string LocalTime(AuditEntry entry) =>
        entry.Timestamp.ToLocalTime().ToString("dd.MM.yyyy  HH:mm", CultureInfo.InvariantCulture);

    internal static IReadOnlyList<string> SampleBackups => ["2027-01-02_10-42-03_184-8ca04229.db"];

    internal static IReadOnlyList<AuditEntry> SampleAudit()
    {
        var time = new DateTimeOffset(new DateTime(2027, 1, 2, 10, 42, 3, DateTimeKind.Local));
        return [
            new(time, "anna", "Создание копии", SampleBackups[0]),
            new(time.AddMinutes(-3), "anna", "Изменение пользователя", "design"),
            new(time.AddMinutes(-8), "editor", "Смена пароля", "editor"),
            new(time.AddMinutes(-9), "editor", "Вход", ""),
            new(time.AddMinutes(-12), "anna", "Создание пользователя", "guest"),
            new(time.AddMinutes(-18), "anna", "Вход", "")
        ];
    }
}
