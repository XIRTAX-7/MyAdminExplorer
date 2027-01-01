<img src="assets/SentinelPath.png" width="64" alt="" />

# SentinelPath

[![Сборка](https://github.com/XIRTAX-7/MyAdminExplorer/actions/workflows/build.yml/badge.svg?branch=master)](https://github.com/XIRTAX-7/MyAdminExplorer/actions/workflows/build.yml)
[![Версия](https://img.shields.io/github/v/release/XIRTAX-7/MyAdminExplorer?color=007d73)](https://github.com/XIRTAX-7/MyAdminExplorer/releases/latest)
[![MIT](https://img.shields.io/badge/license-MIT-132638)](LICENSE)
[English](README.en.md)

Локальный проводник для Windows и Linux. Администратор задаёт, кому и когда можно просматривать каталоги, и скрывает выбранные папки. Пользователь видит список файлов и их размеры. Сервер, облачная учётная запись и отдельная установка .NET не требуются.

**[Скачать](https://github.com/XIRTAX-7/MyAdminExplorer/releases/latest) · [Руководство и Wiki](https://github.com/XIRTAX-7/MyAdminExplorer/wiki) · [Переход с 2.x и 3.x](docs/wiki/Migration.md) · [Все экраны](https://github.com/XIRTAX-7/MyAdminExplorer/wiki/Screenshots)**

![Проводник Avalonia с поиском по текущей папке](docs/screenshots/avalonia-explorer.png)

В обоих клиентах щелчок выделяет строку, двойной щелчок или Enter открывает папку. Поиск работает внутри открытого каталога.

## Выберите клиент

| Платформа | Интерфейс | Архив последней версии |
| --- | --- | --- |
| Windows x64 | WPF | [SentinelPath-Wpf-win-x64.zip](https://github.com/XIRTAX-7/MyAdminExplorer/releases/latest/download/SentinelPath-Wpf-win-x64.zip) |
| Windows x64 | Avalonia | [SentinelPath-Avalonia-win-x64.zip](https://github.com/XIRTAX-7/MyAdminExplorer/releases/latest/download/SentinelPath-Avalonia-win-x64.zip) |
| Linux x64 | Avalonia | [SentinelPath-Avalonia-linux-x64.tar.gz](https://github.com/XIRTAX-7/MyAdminExplorer/releases/latest/download/SentinelPath-Avalonia-linux-x64.tar.gz) |

В Windows обе версии читают один профиль. В Linux нужны графическая среда, `libsecret-tools` и разблокированная связка Secret Service. Сверьте [SHA-256](https://github.com/XIRTAX-7/MyAdminExplorer/releases/latest/download/SHA256SUMS.txt) и распакуйте весь архив. [Команды установки](docs/wiki/Installation.md).

## Первые пять минут

1. Запустите `SentinelPath.Wpf.exe`, `SentinelPath.Avalonia.exe` или `./SentinelPath.Avalonia`. При обновлении сначала [перенесите профиль](docs/wiki/Migration.md).
2. Создайте администратора с собственным паролем из восьми или более символов.
3. Откройте «Пользователи». Создайте обычную запись с доступом на сегодня и добавьте в запреты имя существующей папки.
4. Выйдите и войдите под новой записью. Папка исчезнет из списка. Проверьте также ввод её полного пути.

| Пользователи в WPF | Расписание в Avalonia |
| --- | --- |
| ![Пользователи WPF](docs/screenshots/wpf-users.png) | ![Расписание Avalonia](docs/screenshots/avalonia-access.png) |

## Профиль и восстановление

Оба клиента используют SQLite с SQLCipher и проверяют цифровую подпись ролей, расписаний и запретов. Ключ базы хранится отдельно через DPAPI в Windows или Secret Service в Linux. Пароли хешируются с Argon2id.

При обновлении проверьте подлинность `users.txt` и сохраните его защищённую копию. Войдите под прежним администратором. После переноса и проверки зашифрованной копии приложение удалит старый файл. Остальные администраторы станут обычными пользователями. Для повторного назначения задайте им новые пароли.

В разделе [«Безопасность»](docs/wiki/Security.md) администратор может просмотреть журнал и восстановить профиль. Для расшифровки копии требуется исходный системный ключ.

![Журнал и резервные копии WPF](docs/screenshots/wpf-security.png)

**Границы доступа.** Программа работает в режиме просмотра списка файлов. Ограничения применяются только внутри SentinelPath. Системный проводник и другие программы сохраняют права пользователя ОС. Подпись не исключает возврат ранее подписанной базы. Для изоляции пользователей применяйте системные учётные записи и разрешения файловой системы.

## Разработка

Установите .NET 10 SDK. Имя репозитория и решения сохранено для совместимости с MyAdminExplorer.

```sh
git clone https://github.com/XIRTAX-7/MyAdminExplorer.git
cd MyAdminExplorer
dotnet restore MyAdminExplorer.sln
dotnet build MyAdminExplorer.sln -c Release --no-restore
dotnet test MyAdminExplorer.sln -c Release --no-build
dotnet run --project SentinelPath.Avalonia -c Release --no-build
```

Для WPF в Windows используйте `dotnet run --project MyAdminExplorer -c Release --no-build`.

[Архитектура](docs/architecture.md) · [Формат данных](docs/user-storage-format.md) · [Как помочь](CONTRIBUTING.md) · [История](CHANGELOG.md) · [Лицензия MIT](LICENSE)
