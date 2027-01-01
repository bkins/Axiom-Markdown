[CmdletBinding()]
param([Parameter(Mandatory)][string]$EvidenceDirectory)
$ErrorActionPreference = 'Stop'
$evidence = [IO.Path]::GetFullPath($EvidenceDirectory)
$originalDirectory = [IO.Path]::GetFullPath((Join-Path $evidence 'workspace\RecycleProof'))
$backupDirectory = [IO.Path]::GetFullPath((Join-Path $evidence 'recycle-originals'))
$fixtures = @(Get-Content -LiteralPath (Join-Path $evidence 'recycle-fixture.json') -Raw | ConvertFrom-Json)
if ($fixtures.Count -ne 2) { throw 'Expected the two uniquely owned recycle fixtures.' }
$restored = 0
$alreadyPresent = 0
$shell = $null
$recycle = $null
$ownedByPath = @{}
try {
    # Validate every original and backup before restoring anything.
    foreach ($fixture in $fixtures) {
        $path = [IO.Path]::GetFullPath($fixture.Path)
        $backup = [IO.Path]::GetFullPath($fixture.Backup)
        $name = [IO.Path]::GetFileName($path)
        if (-not [string]::Equals([IO.Path]::GetDirectoryName($path), $originalDirectory, [StringComparison]::OrdinalIgnoreCase) -or
            -not [string]::Equals([IO.Path]::GetDirectoryName($backup), $backupDirectory, [StringComparison]::OrdinalIgnoreCase) -or
            [IO.Path]::GetFileName($backup) -ne $name -or $name -notmatch '^AxiomBatch-[0-9a-f]{32}-[12]\.md$') {
            throw 'Refusing fixture restore outside the exact owned directories/names.'
        }
        if ((Get-FileHash -LiteralPath $backup -Algorithm SHA256).Hash -ne $fixture.Sha256) { throw 'Fixture backup does not match its original hash.' }
        if (Test-Path -LiteralPath $path -PathType Leaf) { continue }
        if ($null -eq $shell) {
            $shell = New-Object -ComObject Shell.Application
            $recycle = $shell.Namespace(10)
        }
        if ($null -eq $recycle) { throw 'The current-user Windows Recycle Bin is unavailable.' }
        $ownedEntries = @(foreach ($item in $recycle.Items()) {
            if ($item.Name -ne $name -and $item.Name -ne [IO.Path]::GetFileNameWithoutExtension($name)) { continue }
            $deletedFrom = [string]$item.ExtendedProperty('System.Recycle.DeletedFrom')
            if ([string]::IsNullOrWhiteSpace($deletedFrom) -or $item.IsFolder) { continue }
            if ([string]::Equals([IO.Path]::GetFullPath($deletedFrom), $originalDirectory, [StringComparison]::OrdinalIgnoreCase)) { $item }
        })
        if ($ownedEntries.Count -ne 1) { throw "Expected exactly one owned recycle entry for $name; original fixture backup is retained." }
        $ownedByPath[$path] = $ownedEntries[0]
    }
    foreach ($fixture in $fixtures) {
        $path = [IO.Path]::GetFullPath($fixture.Path)
        if ($ownedByPath.ContainsKey($path)) {
            if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
                [void]$ownedByPath[$path].InvokeVerb('undelete')
                $deadline = [DateTime]::UtcNow.AddSeconds(10)
                while (-not (Test-Path -LiteralPath $path -PathType Leaf) -and [DateTime]::UtcNow -lt $deadline) { Start-Sleep -Milliseconds 100 }
            }
            if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw 'Owned recycle fixture did not restore before the deadline.' }
            $restored++
        }
        else { $alreadyPresent++ }
        if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $fixture.Sha256) { throw 'Restored fixture bytes differ; no existing file was overwritten by this helper.' }
    }
}
catch {
    $_.Exception.ToString() | Set-Content -LiteralPath (Join-Path $evidence 'recycle-restore-failure.txt')
    throw
}
finally {
    if ($null -ne $recycle) { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($recycle) }
    if ($null -ne $shell) { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($shell) }
}
$result = [ordered]@{ Passed = $true; RestoredFromBin = $restored; AlreadyPresent = $alreadyPresent; OriginalHashesVerified = $fixtures.Count }
$result | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $evidence 'recycle-restore-result.json')
[pscustomobject]$result
