#requires -Version 7.2
using namespace System.IO
using namespace System.IO.Compression
using namespace System.Security.Cryptography
[CmdletBinding()]
param(
    [switch] $SourceOnly,
    [switch] $Force,
    [string] $Version,
    [string] $PublishDirectory,
    [ValidatePattern('^[a-zA-Z0-9_-]{1,24}$')] [string] $SourceRevision
)

$ErrorActionPreference = 'Stop'
$root = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$meta = Get-Content -LiteralPath (Join-Path $root 'version.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if (-not $Version) { $Version = $meta.version }
if (-not $PublishDirectory) { $PublishDirectory = Join-Path $root 'artifacts\publish\win-x64' }

$releaseRoot = Join-Path $root "releases\v$Version"
$portableDir = [Directory]::CreateDirectory((Join-Path $releaseRoot 'portable')).FullName
$sourceDir = [Directory]::CreateDirectory((Join-Path $releaseRoot 'source')).FullName
$suffix = if ($SourceRevision) { "-$SourceRevision" } else { '' }
$srcZip = Join-Path $sourceDir "JerryWorkstation-$Version-source$suffix.zip"
$appZip = Join-Path $portableDir "JerryWorkstation-$Version-win-x64-portable.zip"
if ((Get-Item -LiteralPath $releaseRoot).Attributes -band [FileAttributes]::ReparsePoint) { throw "Unexpected link: $releaseRoot" }
if (-not $Force -and ((Test-Path -LiteralPath $srcZip) -or (!$SourceOnly -and (Test-Path -LiteralPath $appZip)))) {
    throw "Destination exists under $releaseRoot. Pass -Force to replace or use -SourceOnly -SourceRevision r2."
}

function Get-PublicBundleFiles([string]$Folder, [bool]$Source) {
    if ((Get-Item -LiteralPath $Folder).Attributes -band [FileAttributes]::ReparsePoint) { throw "Unexpected link: $Folder" }
    foreach ($item in Get-ChildItem -LiteralPath $Folder -Force) {
        if ($item.Attributes -band [FileAttributes]::ReparsePoint) { continue }
        if ($item.PSIsContainer) {
            if ($item.Name -notmatch '^(\..*|bin|obj|node_modules|artifacts|releases|TestResults|secrets?|private|certs?|keys?|local|userdata|profiles?)$') {
                Get-PublicBundleFiles $item.FullName $Source
            }
            continue
        }
        if ($Source) {
            if ($item.Name -match '(?:^|[._-])(private|secrets?|credentials?|passwords?|tokens?|local|user|settings|appsettings|launchSettings|env)(?:$|[._-])') { continue }
            if ($item.Extension -notin '.cs','.csproj','.props','.xaml','.manifest','.sql','.xml','.md','.ps1','.cjs','.gitignore','.svg','.png','.jpg','.ico','.json') { continue }
            if ($item.Extension -eq '.json' -and $item.Name -notin 'version.json','package.json','package-lock.json' -and
                $item.Name -notmatch '^(hardware|rendering|baseline)(-v\d+(\.\d+)*)?\.json$') { continue }
        } else {
            if ($item.Extension -notin '.exe','.dll','.mui','.pri','.xbf','.winmd','.json','.svg','.png','.ico','.html') { continue }
            if ($item.Extension -eq '.json' -and $item.Name -notmatch '^(JerryWorkstation\.(deps|runtimeconfig)|workloads(\.\w+)?)\.json$') { continue }
        }
        $item
    }
}

function New-VerifiedBundle([string]$Base, [string]$FolderName, [string]$Destination, [FileInfo[]]$Files, [bool]$Overwrite) {
    $partial = "$Destination.$([guid]::NewGuid().ToString('N')).partial"
    $hashes = @{}
    $zip = [ZipFile]::Open($partial, [ZipArchiveMode]::Create)
    try {
        foreach ($file in $Files) {
            $rel = [Path]::GetRelativePath($Base, $file.FullName).Replace('\','/')
            if ($rel.StartsWith('../') -or [Path]::IsPathRooted($rel)) { throw "Outside bundle: $rel" }
            $path = "$FolderName/$rel"
            $hashes.Add($path, (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash)
            [void][ZipFileExtensions]::CreateEntryFromFile($zip, $file.FullName, $path, [CompressionLevel]::Optimal)
        }
    } finally { $zip.Dispose() }
    $read = [ZipFile]::OpenRead($partial)
    try {
        if (!$Files.Count -or $read.Entries.Count -ne $Files.Count) { throw 'Entry count mismatch.' }
        foreach ($entry in $read.Entries) {
            $stream = $entry.Open()
            try { $actual = [Convert]::ToHexString([SHA256]::HashData($stream)) } finally { $stream.Dispose() }
            if ($actual -ne $hashes[$entry.FullName]) { throw "Verification failed: $($entry.FullName)" }
            $hashes.Remove($entry.FullName)
        }
    } finally { $read.Dispose() }
    [File]::Move($partial, $Destination, $Overwrite)
    [pscustomobject]@{ Archive = $Destination; Files = $Files.Count; SHA256 = (Get-FileHash -LiteralPath $Destination).Hash }
}

$sourceFiles = @(
    foreach ($name in '.gitignore','JerryWorkstation.sln','Directory.Build.props','version.json','README.md','README.zh-CN.md','PLAN.md') {
        $item = Get-Item -Force -LiteralPath (Join-Path $root $name)
        if ($item.PSIsContainer -or ($item.Attributes -band [FileAttributes]::ReparsePoint)) { throw "Invalid input: $name" }
        $item
    }
    foreach ($name in 'src','tests','tools','docs','packaging') { Get-PublicBundleFiles (Join-Path $root $name) $true }
    Get-ChildItem -LiteralPath (Join-Path $root 'releases') -File -Filter '*.md' | Where-Object Name -ne 'LATEST.md'
)
if (!$SourceOnly) {
    $clientFiles = @(Get-PublicBundleFiles $PublishDirectory $false)
    if ('JerryWorkstation.exe' -notin $clientFiles.Name) { throw 'Missing release executable.' }
    if ($clientFiles.Count -ne @(Get-ChildItem -LiteralPath $PublishDirectory -Recurse -File -Force).Count) {
        throw 'Unexpected files in publish folder. Inspect before packaging.'
    }
    New-VerifiedBundle $PublishDirectory "JerryWorkstation-$Version-win-x64" $appZip $clientFiles $Force.IsPresent
    $portableInstaller = Join-Path $PSScriptRoot 'Packaging\Install-Portable.ps1'
    if (Test-Path -LiteralPath $portableInstaller) {
        Copy-Item -LiteralPath $portableInstaller -Destination $portableDir -Force
    }
}
New-VerifiedBundle $root "JerryWorkstation-$Version-source" $srcZip $sourceFiles $Force.IsPresent
