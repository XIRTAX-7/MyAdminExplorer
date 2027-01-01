# Установка и первый запуск

Скачайте архив со [страницы релиза](https://github.com/XIRTAX-7/MyAdminExplorer/releases/latest) и файл `SHA256SUMS.txt`. Все три архива включают .NET 10. Распаковывайте в отдельный каталог и сохраняйте рядом с приложением все библиотеки.

## Windows x64

Выберите WPF для Windows или Avalonia для одинакового интерфейса на обеих ОС. Сравните значение из PowerShell со строкой нужного архива в файле сумм.

```powershell
Get-FileHash .\SentinelPath-Wpf-win-x64.zip -Algorithm SHA256
Expand-Archive .\SentinelPath-Wpf-win-x64.zip -DestinationPath .\SentinelPath
.\SentinelPath\SentinelPath.Wpf.exe
```

Для второго клиента замените в командах `Wpf` на `Avalonia`. Архивы не подписаны сертификатом издателя.

## Linux x64

Ориентир для запуска — Ubuntu 24.04 с графическим сеансом X11 или XWayland, библиотеками X11, Fontconfig и поддержкой шрифтов с кириллицей. Для открытия ключа базы нужны `/usr/bin/secret-tool`, работающий Secret Service в пользовательском сеансе D-Bus и разблокированная связка ключей. На Ubuntu установите клиент и при отсутствии службы GNOME Keyring.

```bash
sudo apt install libsecret-tools gnome-keyring
```

После установки службы выйдите из графического сеанса и войдите снова. Если система запросит разблокировку связки ключей, подтвердите её. Не запускайте SentinelPath через sudo. Проверьте архив в каталоге загрузок.

```bash
grep 'SentinelPath-Avalonia-linux-x64.tar.gz$' SHA256SUMS.txt | sha256sum -c -
mkdir -p SentinelPath
tar -xzf SentinelPath-Avalonia-linux-x64.tar.gz -C SentinelPath
./SentinelPath/SentinelPath.Avalonia
```

Распаковывайте только при совпадении суммы. Не запускайте приложение от root.

## Первая учётная запись

При переходе с версий 2.x и 3.x сначала прочтите [инструкцию по переносу](Migration.md). Для чистой установки выберите уникальный логин и пароль от восьми символов, повторите пароль и подтвердите создание. Первая запись получает права администратора. Предустановленных паролей нет.

Выйдите и войдите повторно. Откройте «Безопасность» и [создайте первую копию](Security.md). В Windows клиенты используют один профиль, если работают из одной учётной записи ОС. [Добавьте обычного пользователя](Access.md), чтобы проверить правила.

![Форма входа](https://raw.githubusercontent.com/XIRTAX-7/MyAdminExplorer/master/docs/screenshots/avalonia-login.png)
