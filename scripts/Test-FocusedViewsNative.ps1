[CmdletBinding()]
param([Parameter(Mandatory)][string]$AppPath, [Parameter(Mandatory)][string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
$application = [IO.Path]::GetFullPath($AppPath)
$evidence = [IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $evidence) { throw 'Choose a fresh focused-view evidence directory.' }
$process = Start-Process -FilePath $application -ArgumentList @('--focused-views-probe', ('"' + $evidence + '"')) -WindowStyle Hidden -PassThru
$deadline = [DateTime]::UtcNow.AddSeconds(55)
while (-not $process.HasExited -and [DateTime]::UtcNow -lt $deadline) {
    Start-Sleep -Milliseconds 250
    $process.Refresh()
}
if (-not $process.HasExited) { Stop-Process -Id $process.Id; throw 'Owned focused-view process timed out.' }
$failure = Join-Path $evidence 'failure.txt'
if (Test-Path -LiteralPath $failure) { throw ([IO.File]::ReadAllText($failure)) }
$result = Get-Content -LiteralPath (Join-Path $evidence 'result.json') -Raw | ConvertFrom-Json
if (-not $result.Passed) { throw 'Focused-view checks failed; inspect result.json evidence.' }
$result | ConvertTo-Json -Depth 5
