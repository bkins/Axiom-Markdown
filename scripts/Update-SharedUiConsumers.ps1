#requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)] [string]   $ComponentDirectory
    , [Parameter(Mandatory)] [string[]] $ConsumerRoots
    , [switch]                         $Verify)

$ErrorActionPreference = 'Stop'
$manifestPath         = Join-Path $ComponentDirectory 'component-manifest.json'
$manifest             = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
$packagePath          = Join-Path $ComponentDirectory $manifest.package
if ((Get-FileHash -LiteralPath $packagePath -Algorithm SHA256).Hash -ne $manifest.sha256)
{
    throw 'The component package does not match its manifest.'
}

$consumers = foreach ($consumerRoot in $ConsumerRoots)
{
    $resolvedRoot = (Resolve-Path -LiteralPath $consumerRoot).Path
    $projectPath  = Join-Path $resolvedRoot 'src/Axiom.App/Axiom.App.csproj'
    $projectText  = Get-Content -LiteralPath $projectPath -Raw
    if ($projectText -notmatch '<PackageReference Include="Axiom.Ui" Version="\[[^\]]+\]" />')
    {
        throw "Expected an exact Axiom.Ui package reference in $projectPath."
    }
    [xml] $configuration = Get-Content -LiteralPath (Join-Path $resolvedRoot 'NuGet.config') -Raw
    if (!($configuration.configuration.packageSources.add | Where-Object { $_.key -eq 'AxiomUi' -and $_.value -eq 'dependencies/ui-feed' }))
    {
        throw "Expected the repository-local UI package source in $resolvedRoot."
    }
    $feed        = Join-Path $resolvedRoot 'dependencies/ui-feed'
    $destination = Join-Path $feed $manifest.package
    if ((Test-Path -LiteralPath $destination) -and
        (Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash -ne $manifest.sha256)
    {
        throw "Refusing to replace a different immutable package: $destination"
    }
    $solutions = @(Get-ChildItem -LiteralPath $resolvedRoot -Filter '*.slnx' -File)
    if ($solutions.Count -ne 1) { throw "Expected one solution in $resolvedRoot." }
    [pscustomobject]@{
        Root        = $resolvedRoot
        ProjectPath = $projectPath
        ProjectText = $projectText
        Feed        = $feed
        Destination = $destination
        Solution    = $solutions[0].FullName
    }
}

foreach ($consumer in $consumers)
{
    New-Item -ItemType Directory -Path $consumer.Feed -Force | Out-Null
    Copy-Item -LiteralPath $packagePath -Destination $consumer.Destination
    Copy-Item -LiteralPath $manifestPath -Destination (Join-Path $consumer.Feed 'component-manifest.json')
    Copy-Item -LiteralPath $manifestPath -Destination (Join-Path $consumer.Feed "Axiom.Ui.$($manifest.version).manifest.json")
    $updatedProject = $consumer.ProjectText -replace '(<PackageReference Include="Axiom.Ui" Version=")[^"]+(" />)', "`${1}[$($manifest.version)]`${2}"
    [IO.File]::WriteAllText($consumer.ProjectPath, $updatedProject)
}

if ($Verify)
{
    foreach ($consumer in $consumers)
    {
        & dotnet test $consumer.Solution -c Release --nologo --logger 'trx;LogFileName=shared-ui-consumer.trx' -v quiet
        if ($LASTEXITCODE -ne 0) { throw "Consumer validation failed: $($consumer.Root)" }
    }

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($packagePath)
    try
    {
        $assemblyEntry = $archive.GetEntry('lib/net10.0/Axiom.Ui.dll')
        if (!$assemblyEntry) { throw 'The package has no shared UI assembly.' }
        $stream = $assemblyEntry.Open()
        try { $assemblyHash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) }
        finally { $stream.Dispose() }
    }
    finally { $archive.Dispose() }

    foreach ($consumer in $consumers)
    {
        $assemblyPath = Join-Path $consumer.Root 'src/Axiom.App/bin/Release/net10.0/Axiom.Ui.dll'
        if ((Get-FileHash -LiteralPath $assemblyPath -Algorithm SHA256).Hash -ne $assemblyHash)
        {
            throw "Built consumer does not load the pinned component: $($consumer.Root)"
        }
    }
    Write-Output "Both source tests and consumers validated; shared assembly SHA-256: $assemblyHash"
}
Write-Output "Consumers reference Axiom.Ui $($manifest.informationalVersion). No app or remote feed was published."
