[CmdletBinding()]
param([Parameter(Mandatory)][string]$AppPath, [Parameter(Mandatory)][string]$OutputDirectory)

$ErrorActionPreference = 'Stop'
$application = [IO.Path]::GetFullPath($AppPath)
$evidence = [IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $evidence) { throw 'Choose a fresh workspace-pin evidence directory.' }

$previousStateRoot = $env:AXIOM_MARKDOWN_STATE_ROOT
try {
    $env:AXIOM_MARKDOWN_STATE_ROOT = Join-Path $evidence 'state'
    $process = Start-Process -FilePath $application -ArgumentList @('--workspace-pin-probe', ('"' + $evidence + '"')) -WindowStyle Hidden -PassThru
}
finally {
    [Environment]::SetEnvironmentVariable('AXIOM_MARKDOWN_STATE_ROOT', $previousStateRoot)
}

try {
    $deadline = [DateTime]::UtcNow.AddSeconds(55)
    while (-not $process.HasExited -and [DateTime]::UtcNow -lt $deadline) { Start-Sleep -Milliseconds 250; $process.Refresh() }
    if (-not $process.HasExited) { Stop-Process -Id $process.Id; throw 'Owned workspace-pin process timed out.' }
    if ($process.ExitCode -ne 0) { throw "Workspace-pin process exit code: $($process.ExitCode)" }
    $failure = Join-Path $evidence 'failure.txt'
    if (Test-Path -LiteralPath $failure) { throw ([IO.File]::ReadAllText($failure)) }
    $result = Get-Content -LiteralPath (Join-Path $evidence 'result.json') -Raw | ConvertFrom-Json
    if (-not $result.Passed) { throw 'Workspace-pin checks failed; inspect result.json.' }
    $result | ConvertTo-Json -Depth 6 | Tee-Object -FilePath (Join-Path $evidence 'native-result.json')
}
catch {
    $_.Exception.ToString() | Set-Content -LiteralPath (Join-Path $evidence 'launcher-failure.txt')
    throw
}
