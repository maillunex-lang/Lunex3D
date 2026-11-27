[CmdletBinding()]
param(
    [string]$ProjectRoot,
    [string]$ManifestPath,
    [switch]$CheckSources
)
$ErrorActionPreference = 'Stop'
if (!$ProjectRoot) { $ProjectRoot = Join-Path $PSScriptRoot '../..' }
$root = (Resolve-Path -LiteralPath $ProjectRoot).ProviderPath
if (!$ManifestPath) { $ManifestPath = Join-Path $PSScriptRoot 'Asset-Manifest.csv' }
$rows = @(Import-Csv -LiteralPath $ManifestPath -Encoding UTF8)
if (!$rows.Count) { throw 'Asset manifest is empty.' }
$columns = 'project_path','source_path','guid','sha256','bytes','asset_type','storage_status','recovery_method','meta_sha256'
foreach ($column in $columns) {
    if (!$rows[0].PSObject.Properties[$column]) { throw "Missing manifest column: $column" }
}
$seen = @{}
$problems = [Collections.Generic.List[string]]::new()

function Test-Bytes($Path, $ExpectedHash, [long]$ExpectedBytes = -1) {
    if (!(Test-Path -LiteralPath $Path -PathType Leaf)) { $problems.Add("Missing: $Path"); return }
    if ($ExpectedBytes -ge 0 -and (Get-Item -LiteralPath $Path).Length -ne $ExpectedBytes) {
        $problems.Add("Size mismatch: $Path")
    }
    if ((Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ne $ExpectedHash) {
        $problems.Add("SHA-256 mismatch: $Path")
    }
}

foreach ($row in $rows) {
    if ($row.project_path -notmatch '^Assets/(?!/)[^\\:]+$' -or $row.project_path -match '(^|/)\.\.?(/|$)' -or
        $row.project_path -match '\.meta$' -or $seen.ContainsKey($row.project_path)) {
        throw "Invalid or duplicate project_path: $($row.project_path)"
    }
    $seen[$row.project_path] = $true
    if ($row.storage_status -notin 'project', 'external' -or $row.recovery_method -notin 'checkout', 'copy-exact' -or
        (($row.storage_status -eq 'project') -ne ($row.recovery_method -eq 'checkout')) -or
        $row.sha256 -notmatch '^[a-f0-9]{64}$' -or $row.bytes -notmatch '^\d+$' -or !$row.asset_type) {
        throw "Invalid storage, recovery or integrity fields: $($row.project_path)"
    }
    $file = Join-Path $root $row.project_path
    if ($row.asset_type -eq 'directory') {
        if ($row.storage_status -ne 'project' -or $row.bytes -ne '0' -or
            $row.sha256 -ne 'E3B0C44298FC1C149AFBF4C8996FB92427AE41E4649B934CA495991B7852B855') {
            throw "Invalid directory entry: $($row.project_path)"
        }
        if (!(Test-Path -LiteralPath $file -PathType Container)) { $problems.Add("Missing directory: $file") }
    }
    elseif ($row.storage_status -eq 'project' -or (Test-Path -LiteralPath $file)) {
        Test-Bytes $file $row.sha256 ([long]$row.bytes)
    }
    if ($row.guid -notmatch '^[a-f0-9]{32}$' -or $row.meta_sha256 -notmatch '^[a-f0-9]{64}$') {
        throw "Invalid GUID or .meta hash: $($row.project_path)"
    }
    $meta = "$file.meta"
    Test-Bytes $meta $row.meta_sha256
    if ((Test-Path -LiteralPath $meta -PathType Leaf) -and
        (Get-Content -LiteralPath $meta -Raw) -notmatch "(?m)^guid: $($row.guid)\s*$") {
        $problems.Add("GUID mismatch: $meta")
    }
    if ($row.storage_status -eq 'external') {
        if ($row.source_path -notmatch '^[A-Za-z]:[\\/]') { throw "Absolute source_path required: $($row.project_path)" }
        if ($CheckSources -or !(Test-Path -LiteralPath $file -PathType Leaf)) {
            Test-Bytes $row.source_path $row.sha256 ([long]$row.bytes)
        }
    }
}
if ($problems.Count) { throw ($problems -join [Environment]::NewLine) }
"Asset manifest verified: $($rows.Count) entries. External payloads are checked when missing locally or with -CheckSources."
