param([switch]$ReleaseBuild)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$versionArgs = @()
if ($ReleaseBuild) {
    Push-Location $root
    try { $version = & (Join-Path $PSScriptRoot 'Get-NextVersion.ps1') }
    finally { Pop-Location }
    $versionArgs = @("-p:MapperVersion=$version")
    Write-Host "Building v$version"
}
& dotnet publish (Join-Path $root 'MicroPresets.csproj') -c Release -r win-x64 --self-contained true -o (Join-Path $root 'publish') @versionArgs
if ($LASTEXITCODE -ne 0) { throw 'Helper publish failed.' }
& dotnet publish (Join-Path $root 'Editor\CreatorMicroEditor.csproj') -c Release -r win-x64 --self-contained true -o (Join-Path $root 'publish\editor') @versionArgs
if ($LASTEXITCODE -ne 0) { throw 'Editor publish failed.' }
