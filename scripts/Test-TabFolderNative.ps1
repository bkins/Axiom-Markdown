[CmdletBinding()]
param([Parameter(Mandatory)][string]$AppPath, [Parameter(Mandatory)][string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
$application = [IO.Path]::GetFullPath($AppPath)
$evidence = [IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $evidence) { throw 'Choose a fresh tab-folder evidence directory.' }
$previousStateRoot = $env:AXIOM_MARKDOWN_STATE_ROOT
try {
    $env:AXIOM_MARKDOWN_STATE_ROOT = Join-Path $evidence 'state'
    $process = Start-Process -FilePath $application -ArgumentList @('--tab-folder-probe', ('"' + $evidence + '"')) -WindowStyle Hidden -PassThru
}
finally {
    [Environment]::SetEnvironmentVariable('AXIOM_MARKDOWN_STATE_ROOT', $previousStateRoot)
}
$deadline = [DateTime]::UtcNow.AddSeconds(55)
while (-not $process.HasExited -and [DateTime]::UtcNow -lt $deadline) {
    Start-Sleep -Milliseconds 250
    $process.Refresh()
}
if (-not $process.HasExited) { Stop-Process -Id $process.Id; throw 'Owned tab-folder process timed out.' }
if ($process.ExitCode -ne 0) { throw "Tab-folder process exit code: $($process.ExitCode)" }
$failure = Join-Path $evidence 'failure.txt'
if (Test-Path -LiteralPath $failure) { throw ([IO.File]::ReadAllText($failure)) }
$result = Get-Content -LiteralPath (Join-Path $evidence 'result.json') -Raw | ConvertFrom-Json
if (-not $result.Passed) { throw 'Tab-folder checks failed; inspect result.json evidence.' }
$result | ConvertTo-Json -Depth 5
