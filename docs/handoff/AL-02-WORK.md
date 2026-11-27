# AL-02 · Отчёт директору

27 ноября 2026 · цикл №2 · Windows LUNEX через Termalin

**Результат.** Локальный пакет AL-02 подготовлен. Рекомендуемый статус **in_progress**, до приёмки чистого checkout, восстановления ресурсов и реальной Android-сборки.

| Проверка | Результат |
|---|---|
| Git | 2.56.1.windows.1. Инициализирован локальный main, первый коммит отсутствует, remotes отсутствуют. |
| Ignore и attributes | Проверка реальных и контрольных путей прошла. Unity-кэши, сборки, локальная IDE и типовые секреты игнорируются. Исходники, .meta, пакеты, настройки и манифесты доступны Git. |
| Сценарии | Все четыре разобраны PowerShell 5.1.26100.9818 без ошибок. Test-Repository, Verify-Assets, Test-Environment и Build-Android -DryRun прошли. |
| Toolchain | Unity 6000.3.27f1 (672d562a42a7), API 36/build-tools 36.0.0, NDK r27c, Gradle 9.3.1. Проверены комплектные SDK/NDK/Temurin 17.0.18 и внешние SDK/NDK/Microsoft OpenJDK 17.0.21.1 из AL-01. |
| URP | В декларации 17.0.1, в lock и PackageCache 17.3.0. Подтвердить разрешение пакета в чистой копии. |
| Android | ARM64, IL2CPP, автоповорот влево и вправо. Список явных API пуст, Vulkan подтверждён журналом и приёмкой AL-01. |
| Точка входа | Lunex.Diagnostics.AL01AndroidBuild.Build проверена в исходнике. Dry-run показал команду и предупредил о существующем APK. |
| Ресурсы | Проверены 10 файлов Diagnostics/Settings и их .meta по SHA-256, размеру полезной нагрузки и GUID. Импорты по итогам AL-03 добавляются после приёмки маппинга. |
| APK AL-01 | Builds/AL-01/Lunex-AL-01.apk, 40 365 069 байт. SHA-256: 1A03A9234260D7386B02BCCCEB37E46F281CDA65A261FB78080080CC61208FAE. Совпадает с AL-01-CODEX.md. |

Файлы пакета:

- .git/ (инициализация), .gitignore, .gitattributes.
- Tools/AL-02/Test-Environment.ps1, Build-Android.ps1, Verify-Assets.ps1, Test-Repository.ps1 и Asset-Manifest.csv.
- docs/handoff/AL-02-REPRODUCIBILITY.md и docs/handoff/AL-02-WORK.md.

Основные команды и операции: git --version, git rev-parse --show-toplevel, git init --initial-branch=main, git symbolic-ref --short HEAD, git remote, git --no-optional-locks status, git check-ignore --no-index -v, git check-attr, git ls-files -ci --exclude-standard, Get-Content, Get-Item, Select-String, Get-Process, Get-CimInstance, Get-FileHash, PowerShell Parser.ParseFile, Test-Repository.ps1, Verify-Assets.ps1 -CheckSources, Test-Environment.ps1 и Build-Android.ps1 -DryRun с явными внешними путями. Проверки сценариев выполнены в дочернем PowerShell с RemoteSigned. Фоновые задания не создавались.

Открытые пункты: метаданные параллельно добавленных Assets/AL05, утверждение полного набора ресурсов после AL-03, чистое разрешение URP и подтверждение фактического выбора инструментов Unity в новом журнале. Записи в исходниках и общих статусах принадлежат соответствующим исполнителям и директору.

Порядок закрытия:

1. Директор согласует содержимое и окно без параллельной записи. Проверить метаданные, манифест и список файлов, проверить секреты и создать первый локальный коммит.
2. В отдельно согласованном чистом checkout проверить HEAD, восстановить нужные ресурсы, запустить безопасные проверки и dry-run.
3. После освобождения Unity выполнить сборку в чистой копии. Сверить журнал и версии пакетов, выход Unity, APK, SHA-256, ABI, IL2CPP, SDK, ориентацию и Vulkan.
4. Передать результаты приёмки директору для смены статуса AL-02 на done.
