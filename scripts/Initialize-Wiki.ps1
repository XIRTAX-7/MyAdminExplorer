# Публикуем страницы только по явному запросу на пустой Wiki.
param([string]$Directory = 'wiki')
$ErrorActionPreference = 'Stop'
$files = @(Get-ChildItem -LiteralPath $Directory -Force | Where-Object Name -ne '.git')
if ($files.Count -ne 1 -or $files[0].Name -cne 'Home.md' -or
    $files[0].PSIsContainer -or $files[0].LinkType) { return }
if ((Get-Content $files[0].FullName -Raw -Encoding utf8).Trim() -cne 'SentinelPath') { return }

foreach ($page in Get-ChildItem "$PSScriptRoot/../docs/wiki/*.md") {
    $body = Get-Content $page.FullName -Raw -Encoding utf8
    # В Wiki адреса страниц не содержат расширения файла.
    $body -replace '\]\(([A-Za-z]+)\.md\)', ']($1)' |
        Set-Content -LiteralPath (Join-Path $Directory $page.Name) -Encoding utf8 -NoNewline
}
