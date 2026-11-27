# AL-01 · Диагностическая сборка Android

27 ноября 2026 · Windows LUNEX · C:\LunexMMORPG

| Проверка | Результат |
|---|---|
| APK | C:\LunexMMORPG\Builds\AL-01\Lunex-AL-01.apk |
| Размер файла | 40 365 069 байт |
| SHA-256 | `1A03A9234260D7386B02BCCCEB37E46F281CDA65A261FB78080080CC61208FAE` |
| Журнал Unity | C:\LunexMMORPG\Logs\AL-01-build.log |
| Код завершения Unity | 0. Подтверждён журналом, выходом процесса и файлом C:\LunexMMORPG\Logs\AL-01-build.exitcode.txt |
| Задание Termalin | `gph4eh4378`. Задание вывело код Unity 0. Сам Termalin отметил задание как завершившееся без собственного статуса выхода. |
| Проверка на устройстве | Владелец запустил APK на iQOO 15R (Android 17). На скриншоте из чата видны диагностическая сцена в альбомной ориентации и маркер AL-01 ready / Mobile_RPAsset / Vulkan. |

## Доказательства

- Unity 6000.3.27f1 (672d562a42a7), URP 17.0.1. Android по умолчанию использует уровень качества Mobile со ссылкой на `Assets/Settings/Mobile_RPAsset.asset`. Метод сборки проверяет доступность этого уровня для Android и ссылку на профиль.
- Фактический toolchain, выбранный редактором на LUNEX: SDK в `C:UsersmaillAppDataLocalAndroidSdk`, NDK r27c (`27.2.12479018`) в `C:SOURCELunexUfaToolchainandroid-ndk-r27c`, Microsoft OpenJDK 17.0.21.1, Gradle 9.3.1. Манифест APK показывает compile/target SDK 36 и min SDK 25.
- В сохранённом `ProjectSettings/ProjectSettings.asset` значение `AndroidTargetArchitectures: 2` соответствует ARM64, а `scriptingBackend.Android: 1` — IL2CPP. Unity подтвердила оба значения в журнале перед вызовом BuildPipeline.
- `aapt dump badging` показала единственный ABI `arm64-v8a`. Все нативные библиотеки в APK находятся в `lib/arm64-v8a/`. Заголовок `libil2cpp.so` содержит ELF64 и `e_machine=183` (AArch64). В APK присутствует `assets/bin/Data/Managed/Metadata/global-metadata.dat`.
- В Player Settings включён автоповорот между двумя альбомными ориентациями, обе портретные отключены. В манифесте `UnityPlayerGameActivity` имеет `android:screenOrientation=0xb` (`userLandscape`).
- `apksigner verify --verbose` подтвердил подпись APK по схеме v2 с кодом 0. Пакет `com.lunex.ashes.al01` помечен как отладочный.

## Воспроизведение

Добавлены `Assets/Diagnostics/AL01.unity`, `Assets/Diagnostics/AL01Diagnostic.cs`, `Assets/Diagnostics/Editor/AL01AndroidBuild.cs` и их метаданные. Метод собирает одну диагностическую сцену через BuildPipeline. Выбран отдельный идентификатор пакета `com.lunex.ashes.al01` для внутренней сборки. При старте сцена выводит маркер `AL-01 ready`, имя активного графического пайплайна и графический API, а в журнал также пишет разрешение и ориентацию.

```powershell
$root = 'C:\LunexMMORPG'
Set-Location $root
$unity = 'C:\Users\maill\AppData\Local\UnityEditors\6000.3.27f1\Editor\Unity.exe'
$run = Start-Process -FilePath $unity -ArgumentList @(
  '-batchmode', '-nographics', '-quit', '-projectPath', $root,
  '-buildTarget', 'Android', '-executeMethod', 'Lunex.Diagnostics.AL01AndroidBuild.Build',
  '-logFile', "$root\Logs\AL-01-build.log"
) -PassThru -Wait
$run.ExitCode
```

Первая попытка завершилась с кодом 1 из-за недоступного публичному коду метода Unity для чтения уровня качества. Вызов заменён проверкой доступности уровня Mobile, а `Android: 0` подтверждено в `ProjectSettings/QualitySettings.asset`. Журнал первой попытки сохранён в `Logs/AL-01-build-attempt1.log`.

Скриншот подтверждает установку и запуск до диагностической сцены. Владелец подтвердил, что приложение запустилось без интернета и экран не переходит в портретную ориентацию. Принудительная остановка перед запуском, условия чистой установки и переход между обеими альбомными ориентациями отдельно не подтверждены. Android logcat не получен. Во время сборки adb на LUNEX не обнаружила устройств, журнал C:\LunexMMORPG\Logs\AL-01-adb-devices.log. Обновление общих статусов остаётся за директором после приёмки.
