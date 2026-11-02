[CmdletBinding()]
param([Parameter(Mandatory)][string]$AppPath, [Parameter(Mandatory)][string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
$application = [IO.Path]::GetFullPath($AppPath)
$evidence = [IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $evidence) { throw 'Choose a fresh folder-outline evidence directory.' }
$previousStateRoot = $env:AXIOM_MARKDOWN_STATE_ROOT
try {
    $env:AXIOM_MARKDOWN_STATE_ROOT = Join-Path $evidence 'state'
    $process = Start-Process -FilePath $application -ArgumentList @('--folder-outline-probe', ('"' + $evidence + '"')) -WindowStyle Hidden -PassThru
}
finally {
    [Environment]::SetEnvironmentVariable('AXIOM_MARKDOWN_STATE_ROOT', $previousStateRoot)
}
try {
    $deadline = [DateTime]::UtcNow.AddSeconds(55)
    while (-not $process.HasExited -and [DateTime]::UtcNow -lt $deadline) { Start-Sleep -Milliseconds 250; $process.Refresh() }
    if (-not $process.HasExited) { Stop-Process -Id $process.Id; throw 'Owned folder-outline process timed out.' }
    if ($process.ExitCode -ne 0) { throw "Folder-outline process exit code: $($process.ExitCode)" }
    $failure = Join-Path $evidence 'failure.txt'
    if (Test-Path -LiteralPath $failure) { throw ([IO.File]::ReadAllText($failure)) }
    $result = Get-Content -LiteralPath (Join-Path $evidence 'result.json') -Raw | ConvertFrom-Json
    if (-not $result.Passed) { throw 'Folder-outline checks failed; inspect result.json.' }
    $invariants = @(Get-Content -LiteralPath (Join-Path $evidence 'invariant-files.json') -Raw | ConvertFrom-Json)
    $workspace = [IO.Path]::GetFullPath((Join-Path $evidence 'workspace')) + [IO.Path]::DirectorySeparatorChar
    foreach ($entry in $invariants) {
        $path = [IO.Path]::GetFullPath($entry.Path)
        if (-not $path.StartsWith($workspace, [StringComparison]::OrdinalIgnoreCase)) { throw 'Refusing verification outside the owned workspace.' }
        if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $entry.Sha256) { throw "Saved-file hash mismatch: $path" }
    }
    [ordered]@{ Passed = $true; Native = $result; IndependentSavedHashes = $invariants.Count } | ConvertTo-Json -Depth 6 |
        Tee-Object -FilePath (Join-Path $evidence 'independent-result.json')
}
catch {
    $_.Exception.ToString() | Set-Content -LiteralPath (Join-Path $evidence 'launcher-failure.txt')
    throw
}
