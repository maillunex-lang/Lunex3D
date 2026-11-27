[CmdletBinding()]
param(
    [string]$ProjectRoot,
    [string]$UnityPath = 'C:\Users\maill\AppData\Local\UnityEditors\6000.3.27f1\Editor\Unity.exe',
    [string]$SdkPath, [string]$NdkPath, [string]$JdkPath,
    [switch]$DryRun,
    [ValidateSet('AL-01', 'AL-04', 'AL-04-C4', 'AL-05')][string]$Target = 'AL-01'
)
$ErrorActionPreference = 'Stop'
if (!$ProjectRoot) { $ProjectRoot = Join-Path $PSScriptRoot '../..' }
$root = (Resolve-Path -LiteralPath $ProjectRoot).ProviderPath
$unity = (Get-Item -LiteralPath $UnityPath).FullName
# AL-04 and AL-04-C4 share a method. Verify the active output contract before launch.
$targets = @{
    'AL-01' = @{
        Method = 'Lunex.Diagnostics.AL01AndroidBuild.Build'
        Source = 'Assets/Diagnostics/Editor/AL01AndroidBuild.cs'
        Scene = 'Assets/Diagnostics/AL01.unity'
        Apk = 'Builds/AL-01/Lunex-AL-01.apk'
    }
    'AL-04' = @{
        Method = 'Lunex.AL04.Editor.VisualChecks.Build'
        Source = 'Assets/AL04/Editor/VisualChecks.cs'
        Scene = @('Assets/AL04/VisualLab.unity', 'Assets/AL04/AL04Integration.unity')
        Apk = 'Builds/AL-04/Lunex-AL-04.apk'
        OutputOwner = 'ImportVisuals'
    }
    'AL-04-C4' = @{
        Method = 'Lunex.AL04.Editor.VisualChecks.Build'
        Source = 'Assets/AL04/Editor/VisualChecks.cs'
        Scene = @('Assets/AL04/VisualLab.unity', 'Assets/AL04/AL04Integration.unity')
        Apk = 'Builds/AL-04-C4/Lunex-AL-04-C4.apk'
        OutputOwner = 'Cycle4'
    }
    'AL-05' = @{
        Method = 'Lunex.AL05.Editor.AL05SceneBuilder.Build'
        Source = 'Assets/AL05/Editor/AL05SceneBuilder.cs'
        Scene = 'Assets/AL05/CoastalDiagnostics.unity'
        Apk = 'Builds/AL-05/Lunex-AL-05.apk'
    }
}
$entry = $targets[$Target]
$method = $entry.Method
$source = Join-Path $root $entry.Source
$namespace, $class, $entryMethod = $method -split '\.(?=[^.]+\.[^.]+$)|\.(?=[^.]+$)'
foreach ($scene in $entry.Scene) {
    if (!(Test-Path -LiteralPath (Join-Path $root $scene) -PathType Leaf)) {
        throw "Required scene missing for ${Target}: $scene"
    }
}
if (!(Test-Path -LiteralPath $source -PathType Leaf) -or
    !(Select-String -LiteralPath $source -Pattern "^\s*namespace\s+$([regex]::Escape($namespace))\s*$" -Quiet) -or
    !(Select-String -LiteralPath $source -Pattern "\bclass\s+$class\b" -Quiet) -or
    !(Select-String -LiteralPath $source -Pattern "\bpublic\s+static\s+void\s+$entryMethod\s*\(\s*\)" -Quiet)) {
    throw "$Target entry point is unavailable: $source ($method)."
}
function Assert-BuildOutput {
    if (!$entry.OutputOwner) { return }
    $owner = [regex]::Escape($entry.OutputOwner)
    $folder = [regex]::Escape($entry.Apk.Substring(0, $entry.Apk.LastIndexOf('/') + 1))
    $outputSource = Join-Path (Split-Path -Parent $source) "$($entry.OutputOwner).cs"
    $checks = Get-Content -LiteralPath $source -Raw
    $hasOwner = $checks -match ('\bconst\s+string\s+Out\s*=\s*' + $owner + '\.Output\s*;')
    $outputs = [regex]::Matches($checks, '\blocationPathName\s*=\s*Out\s*\+\s*"([^"]+)"')
    $hasApk = $outputs.Count -eq 1 -and $outputs[0].Groups[1].Value -eq ($entry.Apk -split '/')[-1]
    if (!$hasOwner -or !$hasApk -or !(Test-Path -LiteralPath $outputSource -PathType Leaf) -or
        !(Select-String -LiteralPath $outputSource -Pattern ('\bconst\s+string\s+Output\s*=\s*"' + $folder + '"\s*;') -Quiet)) {
        throw "Build output contract for $Target is absent or has changed. Expected $($entry.Apk)."
    }
}
Assert-BuildOutput
$apk = Join-Path $root $entry.Apk
$logDir = Join-Path $root 'Logs'
$runId = [Guid]::NewGuid().ToString('N')
$log = Join-Path $logDir "AL-02-$runId-unity.log"
$summary = Join-Path $logDir "AL-02-$runId-summary.txt"
$arguments = "-batchmode -nographics -quit -projectPath ""$root"" -buildTarget Android -executeMethod $method -logFile ""$log"""

function Get-BuildConflict {
    Get-Process -Name Unity, UnityShaderCompiler, Unity.ILPP.Runner, bee_backend, il2cpp, UnityLinker, gradle, aapt2 -ErrorAction SilentlyContinue |
        ForEach-Object { "$($_.ProcessName) PID $($_.Id)" }
    Get-CimInstance Win32_Process -Filter "Name = 'java.exe' OR Name = 'javaw.exe'" |
        Where-Object {
            !$_.CommandLine -or $_.CommandLine -match 'GradleDaemon|GradleWrapperMain|GradleMain|com\.android\.tools|org\.jetbrains\.kotlin\.daemon'
        } | ForEach-Object { "$($_.Name) PID $($_.ProcessId)" }
    if (Test-Path -LiteralPath (Join-Path $root 'Temp/UnityLockfile')) { 'Temp/UnityLockfile present' }
}

function Write-BuildRecord([string]$Message) {
    $Message | Tee-Object -FilePath $summary -Append
}

$environment = @{
    ProjectRoot = $root
    UnityPath = $unity
    SdkPath = $SdkPath
    NdkPath = $NdkPath
    JdkPath = $JdkPath
}
$mutex = [Threading.Mutex]::new($false, 'Global\LunexMMORPG-AL02-Android')
$ownsMutex = $false
try {
    try { $ownsMutex = $mutex.WaitOne(0) }
    catch [Threading.AbandonedMutexException] { $ownsMutex = $true }
    if ($DryRun) {
        if ($ownsMutex) { 'Build mutex: available' }
        else { Write-Warning 'Build would be refused: another AL-02 build owns the mutex.' }
        & (Join-Path $PSScriptRoot 'Test-Environment.ps1') @environment
        $busy = @(Get-BuildConflict)
        if ($busy.Count) { Write-Warning ("Build would be refused: " + ($busy -join '; ')) }
        "Dry run: ""$unity"" $arguments"
        "Expected APK: $apk"
        "Unity log: $log"
        "Summary: $summary"
        if (Test-Path -LiteralPath $apk) { Write-Warning "Build would be refused because the target APK already exists." }
        return
    }
    if (!$ownsMutex) { throw 'Another AL-02 build is running.' }
    New-Item -ItemType Directory -Path $logDir -Force | Out-Null
    & (Join-Path $PSScriptRoot 'Test-Environment.ps1') @environment | Tee-Object -FilePath $summary -Append
    $busy = @(Get-BuildConflict)
    if ($busy.Count) { throw ("Build refused: " + ($busy -join '; ')) }
    if (Test-Path -LiteralPath $apk) {
        throw "Archive the existing APK before building so output can be verified as fresh: $apk"
    }
    Assert-BuildOutput
    New-Item -ItemType Directory -Path (Split-Path -Parent $apk) -Force | Out-Null
    Write-BuildRecord "Command: ""$unity"" $arguments"
    $process = Start-Process -FilePath $unity -ArgumentList $arguments -WorkingDirectory $root -PassThru -Wait
    Write-BuildRecord "Unity exit code: $($process.ExitCode)"
    if ($process.ExitCode -ne 0) { throw "Unity exit $($process.ExitCode). See $log." }
    if (!(Test-Path -LiteralPath $apk -PathType Leaf)) { throw "Expected APK not created: $apk" }
    $info = Get-Item -LiteralPath $apk
    if ($info.Length -le 0) { throw "APK is empty: $apk" }
    Write-BuildRecord "APK: $apk"
    Write-BuildRecord "Bytes: $($info.Length)"
    Write-BuildRecord "SHA-256: $((Get-FileHash -LiteralPath $apk -Algorithm SHA256).Hash)"
}
catch {
    if (!$DryRun -and $ownsMutex -and (Test-Path -LiteralPath $logDir -PathType Container)) {
        Write-BuildRecord "ERROR: $($_.Exception.Message)"
    }
    throw
}
finally {
    if ($ownsMutex) { $mutex.ReleaseMutex() }
    $mutex.Dispose()
}
