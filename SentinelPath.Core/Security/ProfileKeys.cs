#nullable enable
using System.Buffers;
using System.Buffers.Text;
using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace SentinelPath.Core.Security;

internal interface IProfileKeys
{
    byte[]? Read();
    void Create(byte[] value);
}

internal sealed class ProfileKeys : IProfileKeys
{
    private const string ServiceError = "Не удалось открыть Secret Service. Установите libsecret-tools, запустите службу и разблокируйте связку ключей.";
    private readonly byte[] _profile;
    private readonly string _directory;

    internal ProfileKeys(string databasePath)
        : this(databasePath, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.DoNotVerify), "SentinelPath.Keys"))
    {
    }

    internal ProfileKeys(string databasePath, string directory)
    {
        var path = Path.GetFullPath(databasePath);
        _profile = SHA256.HashData(Encoding.UTF8.GetBytes(OperatingSystem.IsWindows() ? path.ToUpperInvariant() : path));
        _directory = directory;
    }

    private string KeyPath => Path.IsPathFullyQualified(_directory)
        ? Path.Combine(_directory, Convert.ToHexString(_profile) + ".dpapi")
        : throw new IOException("Не удалось определить системный каталог ключей профиля.");

    public byte[]? Read()
    {
        if (OperatingSystem.IsLinux())
            return SecretTool(null);

        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Нет доступного системного хранилища ключей.");

        try
        {
            using var file = File.OpenRead(KeyPath);
            if (file.Length is <= 0 or > 4096)
                throw new InvalidDataException("Повреждён ключ профиля.");
            var envelope = new byte[file.Length];
            file.ReadExactly(envelope);
            return ProtectedData.Unprotect(envelope, _profile, DataProtectionScope.CurrentUser);
        }
        catch (IOException error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
        catch (CryptographicException error)
        {
            throw new InvalidDataException("Не удалось открыть ключ профиля. Проверьте учётную запись Windows.", error);
        }
    }

    // Вызывается под блокировкой записи профиля. Ключ существующей базы никогда не заменяем.
    public void Create(byte[] value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Length is 0 or > 1024)
            throw new ArgumentException("Недопустимый размер ключа профиля.", nameof(value));

        if (OperatingSystem.IsWindows())
        {
            var path = KeyPath;
            Directory.CreateDirectory(_directory);
            var envelope = ProtectedData.Protect(value, _profile, DataProtectionScope.CurrentUser);
            var temporary = Path.Combine(_directory, Path.GetRandomFileName());
            using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                file.Write(envelope);
                file.Flush(true);
            }

            try
            {
                File.Move(temporary, path, overwrite: false);
            }
            finally
            {
                File.Delete(temporary);
            }
            return;
        }

        if (!OperatingSystem.IsLinux())
            throw new PlatformNotSupportedException("Нет доступного системного хранилища ключей.");

        var existing = Read();
        if (existing != null)
        {
            CryptographicOperations.ZeroMemory(existing);
            throw new IOException("Ключ профиля уже существует.");
        }
        SecretTool(value);
    }

    private byte[]? SecretTool(byte[]? value)
    {
        var start = new ProcessStartInfo("/usr/bin/secret-tool")
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.ArgumentList.Add(value == null ? "lookup" : "store");
        if (value != null) start.ArgumentList.Add("--label=SentinelPath");
        foreach (var attribute in new[] { "application", "SentinelPath", "profile", Convert.ToHexString(_profile) })
            start.ArgumentList.Add(attribute);

        using var process = new Process { StartInfo = start };
        try
        {
            process.Start();
        }
        catch (Win32Exception error)
        {
            throw new IOException(ServiceError, error);
        }

        var buffer = new byte[Base64.GetMaxEncodedToUtf8Length(1024) + 1];
        try
        {
            var error = process.StandardError.ReadToEndAsync();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            using (var input = process.StandardInput.BaseStream)
            {
                if (value != null)
                {
                    Base64.EncodeToUtf8(value, buffer, out _, out var length);
                    input.Write(buffer.AsSpan(0, length));
                }
            }

            var output = process.StandardOutput.BaseStream;
            var count = output.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false,
                cancellationToken: timeout.Token).AsTask().GetAwaiter().GetResult();
            if (count == buffer.Length)
                throw new InvalidDataException("Слишком длинная запись ключа в Secret Service.");
            process.WaitForExitAsync(timeout.Token).GetAwaiter().GetResult();
            // При отсутствии записи libsecret возвращает 1 без сообщения, при сбое пишет в stderr.
            var diagnostic = error.WaitAsync(timeout.Token).GetAwaiter().GetResult();
            if (value == null && process.ExitCode == 1 && count == 0 && diagnostic.Length == 0)
                return null;
            if (process.ExitCode != 0)
                throw new IOException(ServiceError);
            if (value != null) return null;

            if (Base64.DecodeFromUtf8InPlace(buffer.AsSpan(0, count), out var decoded) != OperationStatus.Done ||
                decoded is 0 or > 1024)
                throw new InvalidDataException("Повреждён ключ профиля в Secret Service.");
            return buffer[..decoded];
        }
        catch (OperationCanceledException error)
        {
            throw new IOException("Время ожидания Secret Service истекло. Проверьте связку ключей.", error);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(buffer);
            if (!process.HasExited) process.Kill();
        }
    }
}
