# Участие в разработке

Начните с [инструкции по сборке](README.md#разработка). Для Linux достаточно .NET 10 SDK и графического сеанса для запуска Avalonia. Решение допускает компиляцию WPF на Linux, запуск WPF требует Windows.

Создайте ветку от master. Для исправления ошибки добавьте воспроизводящий тест в MyAdminExplorer.Tests. Общие правила размещайте в SentinelPath.Core. Проверьте сценарий в обоих клиентах и сохраните совместимость с [профилями 2.x](docs/user-storage-format.md).

Для снимков после Release-сборки выполните

```sh
dotnet run --project SentinelPath.Avalonia -c Release --no-build -- --screenshots docs/screenshots
dotnet run --project MyAdminExplorer -c Release --no-build -- --screenshots docs/screenshots
```

Вторая команда предназначена для Windows. Снимки используют вымышленные данные. Проверьте обрезку текста, масштаб и навигацию с клавиатуры. В PR опишите сценарий, результат и проверенные ОС. Не включайте личные профили и пути.

## Выпуск

Обновите Version в Directory.Build.props, CHANGELOG.md и docs/release.md, проверьте ссылки и миграцию. Дождитесь успешной проверки master. Отправка тега vX.Y.Z с той же версией запускает повторную проверку и публикацию трёх архивов вместе с SHA256SUMS.txt. При ошибке проверьте журнал Actions и исправьте причину до следующего выпуска. Не перемещайте опубликованные теги.
