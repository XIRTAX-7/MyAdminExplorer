# SentinelPath

A read-only directory browser for Windows and Linux. Administrators define a local account's access interval, allowed calendar days and hidden folders. The app lists file names and sizes. Its Russian-language UI is available in WPF and Avalonia.

[Download a self-contained build](https://github.com/XIRTAX-7/MyAdminExplorer/releases/latest) · [Wiki](https://github.com/XIRTAX-7/MyAdminExplorer/wiki/English) · [Screenshots](https://github.com/XIRTAX-7/MyAdminExplorer/wiki/Screenshots) · [Русский](README.md)

![Avalonia browser](docs/screenshots/avalonia-explorer.png)

## Getting started

Verify the archive against SHA256SUMS.txt. Extract the entire archive to a new folder. On Windows x64 launch SentinelPath.Wpf.exe or SentinelPath.Avalonia.exe. On Linux x64 install `libsecret-tools`, unlock a Secret Service keyring, use a graphical X11 or XWayland session and run `./SentinelPath.Avalonia` after extracting the tarball.

Create the first administrator with a password of at least eight characters. Open **Пользователи** to add a regular user. Set one continuous time interval, optionally restrict access to odd or even dates, and enter one absolute folder path or folder name per line. Sign out with **Выйти** to check the new account.

Both clients share the current OS user's profile. Before upgrading from 2.x or 3.x, close the app and back up your original users.txt. Copy it into `%LOCALAPPDATA%\SentinelPath` or `~/.local/share/SentinelPath` before first launch. Review administrator roles, remove demo accounts and adapt paths to the target OS. Administrators have unrestricted in-app access. Sign in with the original administrator account. The importer removes users.txt after verifying the encrypted profile and backup. Other administrators become regular users until explicitly promoted with new passwords.

SentinelPath uses SQLCipher, Argon2id and signed access rules. **Безопасность** opens the administrator audit log and encrypted backups. Recovery requires the original DPAPI or Secret Service key. Restoring a backup also rolls back permissions and passwords.

**Scope:** Rules apply inside this app only. The OS account can edit the local profile and access files through other applications. Use OS permissions for isolation.

## Build from source

Install .NET 10 SDK, run `dotnet restore MyAdminExplorer.sln`, then `dotnet build MyAdminExplorer.sln -c Release --no-restore` and `dotnet test MyAdminExplorer.sln -c Release --no-build`. See the [contribution guide](CONTRIBUTING.md) and [MIT license](LICENSE).
