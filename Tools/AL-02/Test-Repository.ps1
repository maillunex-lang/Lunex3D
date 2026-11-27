[CmdletBinding()]
param([string]$ProjectRoot)
$ErrorActionPreference = 'Stop'
if (!$ProjectRoot) { $ProjectRoot = Join-Path $PSScriptRoot '../..' }
$root = (Resolve-Path -LiteralPath $ProjectRoot).ProviderPath
$git = (Get-Command git -CommandType Application).Source
$top = & $git --no-optional-locks -C $root rev-parse --show-toplevel
if ($LASTEXITCODE -ne 0 -or [IO.Path]::GetFullPath($top) -ne $root) { throw "Expected Git root: $root" }
& $git --no-optional-locks -C $root status --short --branch --untracked-files=normal
if ($LASTEXITCODE -ne 0) { throw 'git status failed.' }
$remotes = @(& $git -C $root remote)
if ($LASTEXITCODE -ne 0 -or $remotes.Count) { throw 'Expected a local repository with no remotes.' }
$ignored = @('Library/probe', 'Temp/probe', 'Logs/probe.log', 'Obj/probe', 'UserSettings/probe',
    '.utmp/probe', '.cache/probe', '.idea/workspace.xml', '.vscode/settings.json', 'Game.csproj',
    'Builds/AL-01/Lunex-AL-01.apk', 'release.aab', '.env.local', 'Secrets/test', 'auth/tokens.json',
    'passwords.txt', 'release.keystore')
$included = @('Assets/Diagnostics/AL01.unity', 'Assets/Diagnostics/AL01.unity.meta',
    'Assets/Game/Data/skills.json', 'Packages/manifest.json', 'Packages/packages-lock.json',
    'ProjectSettings/ProjectSettings.asset', 'docs/handoff/AL-03-ASSETS.csv',
    'Tools/AL-02/Build-Android.ps1', 'Tools/AL-02/Asset-Manifest.csv')
foreach ($path in ($ignored + $included)) {
    $rule = & $git -C $root check-ignore --no-index -v -- $path
    $code = $LASTEXITCODE
    $expected = 1
    if ($path -in $ignored) { $expected = 0 }
    if ($code -ne $expected) { throw "Unexpected git check-ignore exit $code for $path (expected $expected)." }
    if ($rule) { $rule } else { "Included: $path" }
}
$trackedIgnored = @(& $git -C $root ls-files -ci --exclude-standard)
if ($LASTEXITCODE -ne 0) { throw 'git ls-files failed.' }
if ($trackedIgnored.Count) { throw "Ignored files already tracked: $($trackedIgnored -join ', ')" }
$attribute = & $git -C $root check-attr text -- Assets/Diagnostics/AL01.unity.meta
if ($LASTEXITCODE -ne 0 -or $attribute -notmatch ': text: unset$') { throw 'Assets must preserve byte content.' }
$attribute
'Repository checks passed.'
