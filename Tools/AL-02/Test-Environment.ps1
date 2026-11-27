[CmdletBinding()]
param(
    [string]$ProjectRoot,
    [string]$UnityPath = 'C:\Users\maill\AppData\Local\UnityEditors\6000.3.27f1\Editor\Unity.exe',
    [string]$SdkPath, [string]$NdkPath, [string]$JdkPath
)
$ErrorActionPreference = 'Stop'
if (!$ProjectRoot) { $ProjectRoot = Join-Path $PSScriptRoot '../..' }
$ProjectRoot = (Resolve-Path -LiteralPath $ProjectRoot).ProviderPath
$editor = Get-Item -LiteralPath $UnityPath
$versionFile = Get-Content -LiteralPath (Join-Path $ProjectRoot 'ProjectSettings/ProjectVersion.txt') -Raw
if ($versionFile -notmatch '(?m)^m_EditorVersion: (\S+)') { throw 'Unity version missing in ProjectVersion.txt.' }
$version = $Matches[1]
if (($editor.VersionInfo.ProductVersion -split '_')[0] -ne $version) {
    throw "Unity version mismatch: project=$version installed=$($editor.VersionInfo.ProductVersion)"
}
$android = Join-Path $editor.DirectoryName 'Data/PlaybackEngines/AndroidPlayer'
if (!$SdkPath) { $SdkPath = Join-Path $android 'SDK' }
if (!$NdkPath) { $NdkPath = Join-Path $android 'NDK' }
if (!$JdkPath) { $JdkPath = Join-Path $android 'OpenJDK' }
foreach ($file in @(
    (Join-Path $SdkPath 'platform-tools/adb.exe'),
    (Join-Path $SdkPath 'platforms/android-36/android.jar'),
    (Join-Path $SdkPath 'build-tools/36.0.0/aapt.exe'),
    (Join-Path $SdkPath 'build-tools/36.0.0/apksigner.bat'),
    (Join-Path $NdkPath 'toolchains/llvm/prebuilt/windows-x86_64/bin/clang.exe'),
    (Join-Path $JdkPath 'bin/java.exe'),
    (Join-Path $JdkPath 'bin/javac.exe'),
    (Join-Path $android 'Tools/gradle/lib/gradle-launcher-9.3.1.jar'),
    (Join-Path $editor.DirectoryName 'Data/il2cpp/build/deploy/il2cpp.exe')
)) {
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Required component missing: $file" }
}
$ndk = Get-Content -LiteralPath (Join-Path $NdkPath 'source.properties') -Raw
$jdk = Get-Content -LiteralPath (Join-Path $JdkPath 'release') -Raw
if ($ndk -notmatch '(?m)^Pkg.Revision\s*=\s*27\.2\.12479018\s*$') { throw "Expected NDK r27c at $NdkPath." }
if ($jdk -notmatch '(?m)^JAVA_VERSION="17\.') { throw "Expected JDK 17 at $JdkPath." }
$manifest = Get-Content -LiteralPath (Join-Path $ProjectRoot 'Packages/manifest.json') -Raw | ConvertFrom-Json
$lock = Get-Content -LiteralPath (Join-Path $ProjectRoot 'Packages/packages-lock.json') -Raw | ConvertFrom-Json
foreach ($package in $manifest.dependencies.PSObject.Properties) {
    if (!$lock.dependencies.PSObject.Properties[$package.Name]) { throw "Declared package is missing from lock: $($package.Name)" }
}
$player = Get-Content -LiteralPath (Join-Path $ProjectRoot 'ProjectSettings/ProjectSettings.asset') -Raw
foreach ($pattern in @(
    '^  AndroidTargetArchitectures: 2\s*$',
    '^  scriptingBackend:\r?\n(?:    [^\r\n]+\r?\n)*?    Android: 1\s*$',
    '^  defaultScreenOrientation: 4\s*$',
    '^  allowedAutorotateToPortrait: 0\s*$',
    '^  allowedAutorotateToPortraitUpsideDown: 0\s*$',
    '^  allowedAutorotateToLandscapeRight: 1\s*$',
    '^  allowedAutorotateToLandscapeLeft: 1\s*$'
)) {
    if ($player -notmatch "(?m)$pattern") { throw "Android PlayerSettings check failed: $pattern" }
}
"Unity: $($editor.VersionInfo.ProductVersion)"
"SDK: $SdkPath (API 36, build-tools 36.0.0)"
Get-Content -LiteralPath (Join-Path $SdkPath 'platform-tools/source.properties') | Where-Object { $_ -match '^Pkg.Revision' }
"NDK: $NdkPath (27.2.12479018)"
"JDK: $JdkPath"
$jdk -split '\r?\n' | Where-Object { $_ -match '^(JAVA_VERSION|IMPLEMENTOR)=' }
'Gradle: Unity launcher 9.3.1'
$urp = 'com.unity.render-pipelines.universal'
"URP declared=$($manifest.dependencies.$urp), locked=$($lock.dependencies.$urp.version)"
if ($manifest.dependencies.$urp -ne $lock.dependencies.$urp.version) {
    Write-Warning 'URP declaration and lock differ. Verify actual package resolution in the approved clean checkout.'
}
$lock.dependencies.PSObject.Properties | ForEach-Object { "$($_.Name) $($_.Value.version) [$($_.Value.source)]" }
'Android: ARM64, IL2CPP, auto-rotation landscape left/right.'
($player -split '\r?\n') | Where-Object { $_ -match 'm_BuildTargetGraphicsAPIs|AndroidMinSdkVersion|AndroidTargetSdkVersion' }
