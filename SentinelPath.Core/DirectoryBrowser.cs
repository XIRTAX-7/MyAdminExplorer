namespace SentinelPath.Core;

public sealed record Entry(string Name, string Path, bool IsDirectory, long? Size);

internal static class DirectoryBrowser
{
    private static readonly StringComparison Comparison = OperatingSystem.IsWindows()
        ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    internal static string NormalizeRule(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value is "." or ".." ||
            value.IndexOfAny(['?', '|', '\n', '\r']) >= 0 || value != value.Trim())
            throw new ArgumentException("Проверьте запреты. Символы ? и | не поддерживаются.");
        if (Path.IsPathFullyQualified(value))
            return LocalPath(value);
        if (value.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || value.Contains('\\'))
            throw new ArgumentException("Укажите абсолютный путь или одно имя папки.");
        return value;
    }

    private static string LocalPath(string path)
    {
        if (!Path.IsPathFullyQualified(path) ||
            OperatingSystem.IsWindows() && (path[1] != ':' || path.Split('\\', '/')
                .Any(part => part.EndsWith(' ') || part.EndsWith('.') && part is not "." and not "..")))
            throw new ArgumentException("Укажите полный путь на локальном диске.");
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }

    internal static IReadOnlyList<Entry> List(string path, List<string> forbidden, CancellationToken token)
    {
        var rules = forbidden.Select(NormalizeRule).ToArray();
        bool Denied(FileSystemInfo item) => rules.Any(rule =>
            string.Equals(rule, item.Name, Comparison) || string.Equals(rule, item.FullName, Comparison));

        if (string.IsNullOrEmpty(path))
        {
            var roots = OperatingSystem.IsWindows()
                ? DriveInfo.GetDrives().Where(d => d.DriveType != DriveType.Network).Select(d => d.RootDirectory)
                : [new DirectoryInfo("/")];
            return roots.Where(d => !Denied(d)).Select(d => new Entry(d.FullName, d.FullName, true, null)).ToList();
        }

        var directory = new DirectoryInfo(LocalPath(path));
        if (OperatingSystem.IsWindows() && new DriveInfo(directory.Root.FullName).DriveType == DriveType.Network)
            throw new ArgumentException("Укажите локальный диск.");
        var ancestors = new Stack<DirectoryInfo>();
        for (var current = directory; current != null; current = current.Parent)
            ancestors.Push(current);
        foreach (var ancestor in ancestors)
        {
            token.ThrowIfCancellationRequested();
            if (Denied(ancestor) || ancestor.Attributes.HasFlag(FileAttributes.ReparsePoint))
                throw new UnauthorizedAccessException("Переход в эту папку запрещён.");
        }

        var result = new List<Entry>();
        foreach (var item in directory.EnumerateFileSystemInfos())
        {
            token.ThrowIfCancellationRequested();
            if ((item is DirectoryInfo && Denied(item)) || item.Attributes.HasFlag(FileAttributes.ReparsePoint))
                continue;
            result.Add(new Entry(item.Name, item.FullName, item is DirectoryInfo, (item as FileInfo)?.Length));
        }
        return result.OrderByDescending(e => e.IsDirectory)
            .ThenBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }
}
