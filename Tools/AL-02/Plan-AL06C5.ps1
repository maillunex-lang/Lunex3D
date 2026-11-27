[CmdletBinding()]
param(
    [string]$ProjectRoot,
    [string]$UnityPath = 'C:\Users\maill\AppData\Local\UnityEditors\6000.3.27f1\Editor\Unity.exe',
    [string]$ConfirmedMethod,
    [string]$MethodSource,
    [string]$ConfirmedSourceSha256,
    [string]$EvidenceLog,
    [string[]]$Scenes,
    [string]$RunId
)
$ErrorActionPreference = 'Stop'
if (!$ProjectRoot) { $ProjectRoot = Join-Path $PSScriptRoot '../..' }
$root = (Resolve-Path -LiteralPath $ProjectRoot).ProviderPath
$unity = Get-Item -LiteralPath $UnityPath
if ((Get-Content -LiteralPath (Join-Path $root 'ProjectSettings/ProjectVersion.txt') -Raw) -notmatch '(?m)^m_EditorVersion: 6000\.3\.27f1\s*$') {
    throw 'Expected Unity project version 6000.3.27f1.'
}
$apkBefore = @(Get-ChildItem -LiteralPath (Join-Path $root 'Builds') -Filter '*.apk' -File -Recurse -ErrorAction Stop)
$protected = foreach ($item in $apkBefore) {
    [pscustomobject]@{path=$item.FullName; bytes=$item.Length; sha256=(Get-FileHash -LiteralPath $item.FullName -Algorithm SHA256).Hash}
}
$busy = @(Get-Process Unity,UnityShaderCompiler,Unity.ILPP.Runner,bee_backend,il2cpp -ErrorAction SilentlyContinue)
$lock = Test-Path -LiteralPath (Join-Path $root 'Temp/UnityLockfile')
if (!$ConfirmedMethod -or !$MethodSource -or !$ConfirmedSourceSha256 -or !$EvidenceLog -or !$Scenes -or !$RunId) {
    [pscustomobject]@{mode='dry-run'; status='awaiting_codex_build_contract'; protectedApks=$protected; unityProcessCount=$busy.Count; unityLock=$lock} | ConvertTo-Json -Depth 5
    return
}
if ($ConfirmedMethod -notmatch '^[A-Za-z_]\w*(?:\.[A-Za-z_]\w*){2,}$' -or $RunId -notmatch '^[A-Za-z0-9][A-Za-z0-9-]{5,40}$') { throw 'Invalid build method or run identifier.' }
function Get-ProjectFile([string]$Name, [string]$Prefix, [string]$Extension) {
    $relative = $Name.Replace('\','/')
    if (!$relative.StartsWith($Prefix, [StringComparison]::OrdinalIgnoreCase) -or $relative -match '(^|/)\.\.?(/|$)' -or !$relative.EndsWith($Extension, [StringComparison]::OrdinalIgnoreCase)) { throw "Invalid project-relative input $Name" }
    $file = Get-Item -LiteralPath (Join-Path $root $relative)
    if ($file.PSIsContainer -or ($file.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw "Invalid input file $Name" }
    return $file
}
$source = Get-ProjectFile $MethodSource 'Assets/' '.cs'
if ((Get-FileHash -LiteralPath $source.FullName -Algorithm SHA256).Hash -ne $ConfirmedSourceSha256) { throw 'Editor source hash differs from the approved contract.' }
$evidence = Get-ProjectFile $EvidenceLog 'Builds/' '.log'
if (!(Select-String -LiteralPath $evidence.FullName -SimpleMatch -Pattern $ConfirmedMethod -Quiet)) { throw 'Build log does not identify the approved method.' }
foreach ($scene in $Scenes) { $null = Get-ProjectFile $scene 'Assets/' '.unity' }
$folder = Join-Path $root "Builds/AL-06-C5/$RunId"
if (Test-Path -LiteralPath $folder) { throw 'Run folder already exists. Pick a fresh run identifier.' }
$sourceText = Get-Content -LiteralPath $source.FullName -Raw
$outputArgs = @()
if ($ConfirmedMethod -in @('Lunex.AL06.Editor.Cycle5.Build','Lunex.AL06.Editor.Cycle5.PrepareAndBuild') -and
    $sourceText -match 'Output\s*=\s*"Builds/AL-06-C5/"' -and
    $sourceText -match 'locationPathName\s*=\s*Output\s*\+\s*"Lunex-AL-06-C5.apk"') {
    if ($Scenes.Count -ne 1 -or $Scenes[0] -ne 'Assets/AL06/CombatArena.unity' -or
        $sourceText -notmatch 'ScenePath\s*=\s*"Assets/AL06/CombatArena.unity"') { throw 'Unexpected scene contract.' }
    $apk = Join-Path $root 'Builds/AL-06-C5/Lunex-AL-06-C5.apk'
    $outputMode = 'fixed_slot_first_build_only'
}
elseif ($sourceText.Contains('-lunexBuildOutput')) {
    $apk = Join-Path $folder 'Lunex-AL-06-C5.apk'
    $outputArgs = @('-lunexBuildOutput',$apk)
    $outputMode = 'parameterized_candidate'
}
else { throw 'No verified APK output contract.' }
if (Test-Path -LiteralPath $apk) { throw 'APK already exists. Approve a fresh output path first.' }
$log = Join-Path $folder 'build.log'
[pscustomobject]@{
    mode='dry-run'
    status='candidate_contract_for_owner_review'
    outputMode=$outputMode
    prerequisites='Confirm scene inputs, output, exact method, toolchain, and sole Unity ownership before launch'
    unity=$unity.FullName
    arguments=@('-batchmode','-quit','-projectPath',$root,'-buildTarget','Android','-executeMethod',$ConfirmedMethod,'-logFile',$log) + $outputArgs
    outputApk=$apk
    scenes=$Scenes
    unityProcessCount=$busy.Count
    unityLock=$lock
    protectedApks=$protected
} | ConvertTo-Json -Depth 5
