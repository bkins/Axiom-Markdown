[CmdletBinding()]
param([Parameter(Mandatory)][string]$AppPath, [Parameter(Mandatory)][string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
$application = [IO.Path]::GetFullPath($AppPath)
$evidence = [IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $evidence) { throw 'Choose a fresh multi-selection evidence directory.' }
$previousStateRoot = $env:AXIOM_MARKDOWN_STATE_ROOT
try {
    $env:AXIOM_MARKDOWN_STATE_ROOT = Join-Path $evidence 'state'
    $process = Start-Process -FilePath $application -ArgumentList @('--multi-selection-probe', ('"' + $evidence + '"')) -WindowStyle Hidden -PassThru
}
finally {
    [Environment]::SetEnvironmentVariable('AXIOM_MARKDOWN_STATE_ROOT', $previousStateRoot)
}
$cleanup = $null
try {
    $deadline = [DateTime]::UtcNow.AddSeconds(55)
    while (-not $process.HasExited -and [DateTime]::UtcNow -lt $deadline) { Start-Sleep -Milliseconds 250; $process.Refresh() }
    if (-not $process.HasExited) { Stop-Process -Id $process.Id; throw 'Owned multi-selection process timed out.' }
    if ($process.ExitCode -ne 0) { throw "Multi-selection process exit code: $($process.ExitCode)" }
    $failure = Join-Path $evidence 'failure.txt'
    if (Test-Path -LiteralPath $failure) { throw ([IO.File]::ReadAllText($failure)) }
    $result = Get-Content -LiteralPath (Join-Path $evidence 'result.json') -Raw | ConvertFrom-Json
    if (-not $result.Passed) { throw 'Multi-selection checks failed; inspect result.json evidence.' }
}
catch {
    $_.Exception.ToString() | Set-Content -LiteralPath (Join-Path $evidence 'launcher-failure.txt')
    throw
}
finally {
    if (Test-Path -LiteralPath (Join-Path $evidence 'recycle-fixture.json')) {
        $cleanup = & (Join-Path $PSScriptRoot 'Restore-MultiSelectionRecycleFixtures.ps1') -EvidenceDirectory $evidence
    }
}
if ($null -eq $cleanup -or $cleanup.RestoredFromBin -ne 2) { throw 'Positive recycle verification requires restoring both exact fixtures from Windows Recycle Bin.' }
$invariants = @(Get-Content -LiteralPath (Join-Path $evidence 'invariant-files.json') -Raw | ConvertFrom-Json)
$workspace = [IO.Path]::GetFullPath((Join-Path $evidence 'workspace')) + [IO.Path]::DirectorySeparatorChar
foreach ($entry in $invariants) {
    $path = [IO.Path]::GetFullPath($entry.Path)
    if (-not $path.StartsWith($workspace, [StringComparison]::OrdinalIgnoreCase)) { throw 'Refusing hash verification outside the owned workspace.' }
    if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $entry.Sha256) { throw "Independent saved-file hash mismatch: $path" }
}
[ordered]@{ Passed = $true; Native = $result; RecycleRestore = $cleanup; IndependentSavedHashes = $invariants.Count } | ConvertTo-Json -Depth 6 |
    Tee-Object -FilePath (Join-Path $evidence 'independent-result.json')
