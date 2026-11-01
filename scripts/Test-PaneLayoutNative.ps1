[CmdletBinding()]
param([Parameter(Mandatory)][string]$AppPath, [Parameter(Mandatory)][string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
$appPath = [IO.Path]::GetFullPath($AppPath)
$outputPath = [IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $outputPath) { throw 'Choose a fresh pane-layout evidence directory.' }

function Invoke-PaneLayoutPhase([string]$flag, [string]$phase) {
    $process = Start-Process -FilePath $appPath -ArgumentList @($flag, ('"' + $outputPath + '"')) -WindowStyle Hidden -PassThru
    $deadline = [DateTime]::UtcNow.AddSeconds(55)
    while (-not $process.HasExited -and [DateTime]::UtcNow -lt $deadline) {
        Start-Sleep -Milliseconds 250
        $process.Refresh()
    }
    if (-not $process.HasExited) { Stop-Process -Id $process.Id; throw "Owned pane-layout $phase timed out." }
    if ($process.ExitCode -ne 0) { throw "Pane-layout $phase exit code: $($process.ExitCode)" }
    $failure = Join-Path $outputPath ($phase + '-failure.txt')
    if (Test-Path -LiteralPath $failure) { throw ([IO.File]::ReadAllText($failure)) }
    $result = Get-Content -LiteralPath (Join-Path $outputPath ($phase + '.json')) -Raw | ConvertFrom-Json
    if (-not $result.Passed) { throw "Pane-layout $phase checks failed; inspect $phase.json evidence." }
    return $result
}

$first = Invoke-PaneLayoutPhase '--pane-layout-probe' 'phase-one'
$second = Invoke-PaneLayoutPhase '--pane-layout-restart-probe' 'phase-two'
[ordered]@{ Passed = $true; PhaseOne = $first; PhaseTwo = $second } | ConvertTo-Json -Depth 6
