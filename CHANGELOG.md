# История изменений

## [4.0.0] - 2027-01-01

- Общий профиль WPF и Avalonia переехал в SQLite с SQLCipher и миграциями EF Core. Ключ хранится в DPAPI или Secret Service.
- Добавлены подпись прав, Argon2id и перенос проверенного users.txt при входе администратора.
- Раздел «Безопасность» показывает последние 200 событий и позволяет создавать и восстанавливать зашифрованные копии.
- Для обновления с 2.x и 3.x следуйте [инструкции](docs/wiki/Migration.md). Старые клиенты не открывают новый профиль.

## [3.1.0] - 2027-01-01

- Новый интерфейс WPF и Avalonia. Переработаны вход, боковая панель, проводник и управление пользователями.
- Выделение строки сохраняется после ухода фокуса. В обоих клиентах один щелчок выбирает папку, двойной щелчок или Enter открывает её.
- Визуальные состояния кнопок для наведения, нажатия, клавиатурного фокуса и недоступных действий. Общий значок приложения и поиск по текущему каталогу.
- Одинаковый поиск пользователей, отдельный редактор доступа и пять сопоставимых экранов в обоих клиентах. В GitHub Actions добавлены проверки взаимодействия с WPF и Avalonia.

## [3.0.0] - 2027-01-01

- Клиенты Avalonia для Windows и Linux, WPF для Windows и общее ядро .NET 10.
- Проверка вложенных папок, паритета и периода при навигации, режим доступа каждый день.
- Создание администратора вместо паролей по умолчанию. Профиль перенесён в каталог пользователя, добавлена атомарная запись.
- [Переход с 2.x](docs/wiki/Migration.md), руководство, снимки интерфейса и автономные сборки в GitHub Releases.

## [2.0.0] - 2026-06-06

### Added
- Service layer: `FileUserRepository`, `AuthService`, `AccessPolicyService`
- PBKDF2 password hashing with automatic MD5 migration on login
- xUnit test project covering repository, auth, access policy, and hasher
- GitHub Actions CI (build, test, release artifact)
- Documentation: architecture, storage format, ADR decisions
- Sample `users.txt` auto-copy on first launch
- Unified WPF theme and window titles

### Changed
- Target framework upgraded from .NET Framework 4.5.2 to 4.8
- Removed Syncfusion and Xamarin.Forms dependencies
- Replaced GPL-3.0 with MIT license

### Fixed
- `ChangePass` corrupting `users.txt` (wrong `:` delimiter)
- Access expiry check using full `DateTime` instead of day-only math
- Disk icon not loading in TreeView converter
- Hardcoded `admin/admin` backdoor removed from login form
- Duplicate entries in forbidden folder list

### Removed
- Syncfusion WPF controls
- Dead Xamarin.Forms dependency
- Empty catch blocks in critical paths

## [1.0.0] - 2017

- Initial WPF application with admin panel and restricted file explorer
