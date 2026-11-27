# AL-08 Coast import helper. DRY-RUN by default.
# Wrapper around coast_import_dry_run.py
[CmdletBinding()]
param(
    [switch]$ExecuteCopy,
    [string]$Manifest = "C:\LunexMMORPG\docs\handoff\AL-03-COAST-IMPORT-MANIFEST.csv",
    [string]$ProjectRoot = "C:\LunexMMORPG",
    [string]$Report = "C:\LunexMMORPG\Tools\AL-08-Prep\last-dry-run.json"
)

$py = "C:\LunexMMORPG\Tools\AL-08-Prep\coast_import_dry_run.py"
$argsList = @(
    $py,
    "--manifest", $Manifest,
    "--project-root", $ProjectRoot,
    "--report", $Report
)
if ($ExecuteCopy) {
    $argsList += "--execute-copy"
}
Write-Host "AL-08 Coast import wrapper -> python dry-run tool"
& python @argsList
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}
