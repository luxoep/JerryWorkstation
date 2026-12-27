#requires -Version 7.2
# Rebuild the download index after packaging or refreshing the source archive.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$meta = Get-Content -LiteralPath (Join-Path $root 'version.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$ver = [string]$meta.version
$msixVer = [string]$meta.msixVersion
$releaseDate = [string]$meta.releaseDate
if ($ver -notmatch '^\d+\.\d+\.\d+$' -or $msixVer -ne "$ver.0") { throw 'Invalid release metadata.' }
$releaseDir = Join-Path $root "releases\v$ver"
$stem = "installer/JerryWorkstation-$msixVer-x64"
$expected = @(
    'installer/Install-Msix.ps1'
    "$stem.cer"
    "$stem.msix"
    "$stem.verification.json"
    "source/JerryWorkstation-$ver-source.zip"
)
$hashes = @{}
foreach ($file in Get-ChildItem -LiteralPath $releaseDir -File -Recurse -Force) {
    $rel = [IO.Path]::GetRelativePath($releaseDir, $file.FullName).Replace('\','/')
    if ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Unexpected link: $rel" }
    if ($rel -ceq 'SHA256SUMS.txt') { continue }
    if ($rel -cnotin $expected) { throw "Unexpected release file: $rel" }
    $hashes.Add($rel, (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash)
}
if ($hashes.Count -ne $expected.Count) { throw 'Incomplete release.' }
$msixReport = Get-Content -LiteralPath (Join-Path $releaseDir "$stem.verification.json") -Raw | ConvertFrom-Json
if (!$msixReport.SignatureMatches -or $msixReport.Version -ne $msixVer -or
    $msixReport.PackageSHA256 -ne $hashes["$stem.msix"] -or $msixReport.CertificateSHA256 -ne $hashes["$stem.cer"] -or
    $hashes['installer/Install-Msix.ps1'] -ne (Get-FileHash -LiteralPath (Join-Path $PSScriptRoot 'Packaging\Install-Msix.ps1')).Hash) {
    throw 'Release files do not match the verification report or current installation helper.'
}
$expected | ForEach-Object { "$($hashes[$_])  $_" } |
    Set-Content -LiteralPath (Join-Path $releaseDir 'SHA256SUMS.txt') -Encoding UTF8

# Update releases/LATEST.md
$sourceHash = $hashes["source/JerryWorkstation-$ver-source.zip"]
$base = "https://github.com/luxoep/JerryWorkstation/releases/download/v$ver"
$latestMd = @"
# Jerry Workstation Professional $ver

Windows 11 x64 · $releaseDate · Simplified Chinese interface · Self-signed MSIX

[Release notes](https://github.com/luxoep/JerryWorkstation/releases/tag/v$ver) · [Installation guide](../docs/guides/MSIX.md) · [All checksums]($base/SHA256SUMS.txt) · [History](CHANGELOG.md)

| Download | Use | SHA-256 |
| --- | --- | --- |
| [Signed MSIX]($base/JerryWorkstation-$msixVer-x64.msix) | Install or upgrade on Windows | ``$($msixReport.PackageSHA256)`` |
| [Public certificate]($base/JerryWorkstation-$msixVer-x64.cer) | Verify the publisher before trusting | ``$($msixReport.CertificateSHA256)`` |
| [Source archive]($base/JerryWorkstation-$ver-source.zip) | Source, tests and documentation | ``$sourceHash`` |

[Optional installation helper]($base/Install-Msix.ps1) · [Signature report]($base/JerryWorkstation-$msixVer-x64.verification.json)

## 中文说明

当前版本 v$ver。仅提供签名 MSIX 安装包。首次安装前请阅读[证书与升级说明](../docs/guides/MSIX.md)。
"@
$latestMd | Set-Content -LiteralPath (Join-Path $root 'releases\LATEST.md') -Encoding UTF8
