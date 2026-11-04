#requires -Version 7.0
[CmdletBinding()]
param([string] $OutputDirectory)

$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path $PSScriptRoot -Parent
$componentRoot  = Join-Path $repositoryRoot 'src/Axiom.Clipboard'
$commit         = (& git -C $repositoryRoot rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0) { throw 'Cannot identify the clipboard source commit.' }
if (& git -C $repositoryRoot status --porcelain -- src/Axiom.Clipboard)
{
    throw 'Commit the shared clipboard source before packaging.'
}
[xml] $project = Get-Content -LiteralPath (Join-Path $componentRoot 'Axiom.Clipboard.csproj') -Raw
$version = [string] $project.Project.PropertyGroup.Version
$identity = "$version+$($commit.Substring(0, 12))"
if (!$OutputDirectory) { $OutputDirectory = Join-Path $repositoryRoot ".tools/shared-clipboard/$identity" }
if (Test-Path -LiteralPath $OutputDirectory) { throw 'Choose a new output directory; packages are immutable.' }
& dotnet pack (Join-Path $componentRoot 'Axiom.Clipboard.csproj') -c Release -o $OutputDirectory --nologo `
    "-p:InformationalVersion=$identity" "-p:RepositoryCommit=$commit" -p:ContinuousIntegrationBuild=true -v quiet
if ($LASTEXITCODE -ne 0) { throw 'Shared clipboard packaging failed.' }
$package = Join-Path $OutputDirectory "Axiom.Clipboard.$version.nupkg"
$files = @(Get-ChildItem -LiteralPath $componentRoot -Recurse -File |
    Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' } |
    Sort-Object FullName |
    ForEach-Object { [ordered]@{ path = [IO.Path]::GetRelativePath($repositoryRoot, $_.FullName).Replace('\', '/'); sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash } })
$manifest = [ordered]@{ package = [IO.Path]::GetFileName($package); version = $version; informationalVersion = $identity; sourceCommit = $commit; sha256 = (Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash; files = $files }
$manifest | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $OutputDirectory 'component-manifest.json') -Encoding utf8
Write-Output "Prepared $identity in $OutputDirectory. No feed or app was published."
