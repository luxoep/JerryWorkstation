#requires -Version 7.2
<#
.SYNOPSIS
Unified versioned release pipeline for Jerry Workstation:
syncs version files -> builds -> runs all 4 test suites -> publishes x64 ->
builds & verifies signed MSIX -> creates portable & source ZIPs ->
writes releases/v<ver>/SHA256SUMS.txt and updates releases/LATEST.md.
#>
[CmdletBinding()]
param(
    [string] $Version,
    [switch] $SkipLiveKnowledge,
    [switch] $SkipTests
)
$ErrorActionPreference = 'Stop'
$root = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$versionFile = Join-Path $root 'version.json'
$meta = Get-Content -LiteralPath $versionFile -Raw -Encoding UTF8 | ConvertFrom-Json
if ($Version) {
    if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Expected SemVer X.Y.Z, got: $Version" }
    $meta.version = $Version
    $meta.msixVersion = "$Version.0"
    $meta.releaseDate = (Get-Date).ToString('yyyy-MM-dd')
    $meta | ConvertTo-Json | Set-Content -LiteralPath $versionFile -Encoding UTF8
}
$ver = [string]$meta.version
$msixVer = [string]$meta.msixVersion
$releaseDate = [string]$meta.releaseDate

# Sync Directory.Build.props and packaging/AppxManifest.xml
$propsPath = Join-Path $root 'Directory.Build.props'
$props = [xml](Get-Content -LiteralPath $propsPath -Raw -Encoding UTF8)
$props.Project.PropertyGroup.Version = $ver
$props.Project.PropertyGroup.AssemblyVersion = $msixVer
$props.Project.PropertyGroup.FileVersion = $msixVer
$props.Project.PropertyGroup.InformationalVersion = $ver
$props.Save($propsPath)

$manifestPath = Join-Path $root 'packaging\AppxManifest.xml'
$manifest = [xml]::new()
$manifest.PreserveWhitespace = $true
$manifest.Load($manifestPath)
$manifest.Package.Identity.Version = $msixVer
$manifest.Save($manifestPath)

Write-Host "=== Release Pipeline: Jerry Workstation v$ver (MSIX $msixVer) ===" -ForegroundColor Cyan

# 1. Build Solution
& dotnet build (Join-Path $root 'JerryWorkstation.sln') -c Release --nologo -v:minimal
if ($LASTEXITCODE -ne 0) { throw 'Solution build failed.' }

# 2. Run all 4 test projects
if (-not $SkipTests) {
    foreach ($proj in 'JerryWorkstation.Core.Tests','JerryWorkstation.Storage.Tests','JerryWorkstation.Studio.Tests') {
        & dotnet run --project (Join-Path $root "tests\$proj") -c Release --no-build
        if ($LASTEXITCODE -ne 0) { throw "$proj failed." }
    }
    $kArgs = @('run','--project',(Join-Path $root 'tests\JerryWorkstation.Knowledge.Tests'),'-c','Release','--no-build')
    if (-not $SkipLiveKnowledge) { $kArgs += @('--','--live') }
    & dotnet @kArgs
    if ($LASTEXITCODE -ne 0) { throw 'JerryWorkstation.Knowledge.Tests failed.' }
}

# 3. Clean self-contained x64 publish
$publishDir = Join-Path $root 'artifacts\publish\win-x64'
if (Test-Path -LiteralPath $publishDir) {
    $resolved = (Resolve-Path -LiteralPath $publishDir).Path
    if ($resolved -ne [IO.Path]::GetFullPath($publishDir) -or
        ((Get-Item -LiteralPath $resolved).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw 'Unexpected publish directory.'
    }
    [IO.Directory]::Move($resolved, (Join-Path $root ("artifacts\publish\previous-" + [Guid]::NewGuid().ToString('N'))))
}
& dotnet publish (Join-Path $root 'src\JerryWorkstation.App') -c Release -r win-x64 --self-contained true `
    -p:WindowsAppSDKSelfContained=true -p:DebugType=None -o $publishDir --nologo -v:minimal
if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }

# 4. Build & independently verify MSIX
$releaseDir = [IO.Directory]::CreateDirectory((Join-Path $root "releases\v$ver")).FullName
$installerDir = Join-Path $releaseDir 'installer'
$msixReport = & (Join-Path $PSScriptRoot 'Packaging\Build-Msix.ps1') -PublishDirectory $publishDir -OutputDirectory $installerDir -Version $ver -MsixVersion $msixVer

# 5. Bundle verified portable & source ZIPs
$bundles = & (Join-Path $PSScriptRoot 'Bundle-Release.ps1') -Force -Version $ver -PublishDirectory $publishDir

# 6. Write SHA256SUMS.txt
$sums = Get-ChildItem -LiteralPath $releaseDir -Recurse -File |
    Where-Object { $_.Name -ne 'SHA256SUMS.txt' } |
    Sort-Object FullName |
    ForEach-Object {
        $h = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash
        $rel = [IO.Path]::GetRelativePath($releaseDir, $_.FullName).Replace('\','/')
        "$h  $rel"
    }
$sumsPath = Join-Path $releaseDir 'SHA256SUMS.txt'
$sums | Set-Content -LiteralPath $sumsPath -Encoding UTF8

# 7. Update releases/LATEST.md
$portableHash = ($bundles | Where-Object Archive -like '*-portable.zip').SHA256
$sourceHash = ($bundles | Where-Object Archive -like '*-source.zip').SHA256
$base = "https://github.com/luxoep/JerryWorkstation/releases/download/v$ver"
$latestMd = @"
# Jerry Workstation Professional $ver

Windows 11 x64 · $releaseDate · Simplified Chinese interface

[Release notes](https://github.com/luxoep/JerryWorkstation/releases/tag/v$ver) · [Installation guide](../docs/guides/MSIX.md) · [All checksums]($base/SHA256SUMS.txt) · [History](CHANGELOG.md)

| Download | Use | SHA-256 |
| --- | --- | --- |
| [Portable ZIP]($base/JerryWorkstation-$ver-win-x64-portable.zip) | Extract the entire folder and run JerryWorkstation.exe | ``$portableHash`` |
| [Signed MSIX]($base/JerryWorkstation-$msixVer-x64.msix) | Self-signed test package for Windows | ``$($msixReport.PackageSHA256)`` |
| [Public certificate]($base/JerryWorkstation-$msixVer-x64.cer) | Verify the publisher before trusting | ``$($msixReport.CertificateSHA256)`` |
| [Source archive]($base/JerryWorkstation-$ver-source.zip) | Source, tests and documentation | ``$sourceHash`` |

[Portable installer]($base/Install-Portable.ps1) · [MSIX installer]($base/Install-Msix.ps1) · [Signature report]($base/JerryWorkstation-$msixVer-x64.verification.json)

## 中文说明

当前版本 v$ver。便携包解压后可直接运行。安装 MSIX 前请阅读[证书与升级说明](../docs/guides/MSIX.md)。
"@
$latestMd | Set-Content -LiteralPath (Join-Path $root 'releases\LATEST.md') -Encoding UTF8

Write-Host "=== Release v$ver Ready: $releaseDir ===" -ForegroundColor Green
$msixReport | Format-List
$bundles | Format-Table -AutoSize
