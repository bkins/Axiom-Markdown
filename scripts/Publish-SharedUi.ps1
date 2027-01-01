#requires -Version 7.0
[CmdletBinding()]
param([string] $OutputDirectory)

$ErrorActionPreference = 'Stop'
$repositoryRoot       = Split-Path $PSScriptRoot -Parent
$componentRoot        = Join-Path $repositoryRoot 'src/Axiom.Ui'
$commit               = (& git -C $repositoryRoot rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0) { throw 'Cannot identify the component source commit.' }
if (& git -C $repositoryRoot status --porcelain -- src/Axiom.Ui scripts/Publish-SharedUi.ps1)
{
    throw 'Commit the shared component and packaging script before packaging.'
}

[xml] $project        = Get-Content -LiteralPath (Join-Path $componentRoot 'Axiom.Ui.csproj') -Raw
$version             = [string] $project.Project.PropertyGroup.Version
$informationalVersion = "$version+$($commit.Substring(0, 12))"
if (!$OutputDirectory)
{
    $OutputDirectory = Join-Path $repositoryRoot ".tools/shared-ui/$informationalVersion"
}
if (Test-Path -LiteralPath $OutputDirectory) { throw 'Choose a new component output directory; packages are immutable.' }

& dotnet pack (Join-Path $componentRoot 'Axiom.Ui.csproj') -c Release -o $OutputDirectory --nologo `
    "-p:InformationalVersion=$informationalVersion" "-p:RepositoryCommit=$commit" -p:ContinuousIntegrationBuild=true
if ($LASTEXITCODE -ne 0) { throw 'Shared UI packaging failed.' }

$packagePath = Join-Path $OutputDirectory "Axiom.Ui.$version.nupkg"
$sourceFiles = @(Get-ChildItem -LiteralPath $componentRoot -Recurse -File |
                Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' } |
                Sort-Object FullName |
                ForEach-Object {
                    [ordered]@{
                        path   = [IO.Path]::GetRelativePath($repositoryRoot, $_.FullName).Replace('\', '/')
                        sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash
                    }
                })
[ordered]@{
    package              = "Axiom.Ui.$version.nupkg"
    version              = $version
    informationalVersion = $informationalVersion
    sourceRepository     = 'https://github.com/bkins/Axiom-Markdown'
    sourceCommit         = $commit
    sha256               = (Get-FileHash -LiteralPath $packagePath -Algorithm SHA256).Hash
    files                = $sourceFiles
} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $OutputDirectory 'component-manifest.json') -Encoding utf8
Write-Output "Prepared $informationalVersion in $OutputDirectory. No package feed or application release was published."
