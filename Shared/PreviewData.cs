using System;
using System.Collections.Generic;
using SentinelPath.Core;

namespace SentinelPath.Preview;

// Одни и те же вымышленные данные для визуального сравнения клиентов.
internal static class PreviewData
{
    internal const string Login = "anna";
    internal const string Folder = @"D:\Студия";
    internal static IReadOnlyList<Account> DemoAccounts()
    {
        var from = new DateTime(2027, 1, 1);
        var to = new DateTime(2027, 12, 31);
        return [
            new(Login, true, from, to, 0, 24, 0, []),
            new("design", false, from, to, 9, 18, 1, ["Архив", "Сметы"]),
            new("editor", false, from, to, 8, 20, 0, ["Сметы"]),
            new("guest", false, from, to, 10, 16, 2, ["Архив", "Сметы", "Проекты"])
        ];
    }

    internal static IReadOnlyList<Entry> DemoEntries(string path) =>
    [
        new("Архив", path, true, null), new("Документы", path, true, null),
        new("Макеты", path, true, null), new("Проекты", path, true, null),
        new("Сметы", path, true, null), new("Каталог.pdf", path, false, 2658422),
        new("Обложка.png", path, false, 903824), new("План работ.xlsx", path, false, 42007)
    ];
}
