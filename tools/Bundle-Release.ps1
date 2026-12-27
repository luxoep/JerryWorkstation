#requires -Version 7.2
using namespace System.IO
using namespace System.IO.Compression
using namespace System.Security.Cryptography
[CmdletBinding()]
param(
    [switch] $Force,
    [string] $Version,
    [ValidatePattern('^[a-zA-Z0-9_-]{1,24}$')] [string] $SourceRevision
)

$ErrorActionPreference = 'Stop'
$root = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$meta = Get-Content -LiteralPath (Join-Path $root 'version.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if (-not $Version) { $Version = $meta.version }

if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw 'Expected a version number in X.Y.Z format.' }
$releaseRoot = Join-Path $root "releases\v$Version"
$sourceDir = [Directory]::CreateDirectory((Join-Path $releaseRoot 'source')).FullName
$suffix = if ($SourceRevision) { "-$SourceRevision" } else { '' }
$srcZip = Join-Path $sourceDir "JerryWorkstation-$Version-source$suffix.zip"
if ((Get-Item -LiteralPath $releaseRoot).Attributes -band [FileAttributes]::ReparsePoint) { throw "Unexpected link: $releaseRoot" }
if ((Get-Item -LiteralPath $sourceDir).Attributes -band [FileAttributes]::ReparsePoint) { throw "Unexpected link: $sourceDir" }
if (-not $Force -and (Test-Path -LiteralPath $srcZip)) {
    throw "Destination exists under $releaseRoot. Pass -Force to replace or use -SourceRevision r2."
}

function Get-PublicBundleFiles([string]$Folder) {
    if ((Get-Item -LiteralPath $Folder).Attributes -band [FileAttributes]::ReparsePoint) { throw "Unexpected link: $Folder" }
    foreach ($item in Get-ChildItem -LiteralPath $Folder -Force) {
        if ($item.Attributes -band [FileAttributes]::ReparsePoint) { continue }
        if ($item.PSIsContainer) {
            if ($item.Name -notmatch '^(\..*|bin|obj|node_modules|artifacts|releases|TestResults|secrets?|private|certs?|keys?|local|userdata|profiles?)$') {
                Get-PublicBundleFiles $item.FullName
            }
            continue
        }
        if ($item.Name -match '(?:^|[._-])(private|secrets?|credentials?|passwords?|tokens?|local|user|settings|appsettings|launchSettings|env)(?:$|[._-])') { continue }
        if ($item.Extension -notin '.cs','.csproj','.props','.xaml','.manifest','.sql','.xml','.md','.ps1','.cjs','.gitignore','.svg','.png','.jpg','.ico','.json') { continue }
        if ($item.Extension -eq '.json' -and $item.Name -notin 'version.json','package.json','package-lock.json' -and
            $item.Name -notmatch '^(hardware|rendering|baseline)(-v\d+(\.\d+)*)?\.json$') { continue }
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
    # Only the project's verified public DER certificate may be included as source.
    $public = Get-Item -LiteralPath (Join-Path $root 'packaging\JerryWorkstation-Professional.cer')
    if (($public.Attributes -band [FileAttributes]::ReparsePoint) -or
        (Get-FileHash -LiteralPath $public.FullName).Hash -ne '3CA697EBDE723C3932852AA5134F97590198A9DD261B95C1718391CCBF69BD3F') {
        throw 'Review the public certificate before including it in the source archive.'
    }
    $public
    foreach ($name in '.gitignore','JerryWorkstation.sln','Directory.Build.props','version.json','README.md','README.zh-CN.md','PLAN.md') {
        $item = Get-Item -Force -LiteralPath (Join-Path $root $name)
        if ($item.PSIsContainer -or ($item.Attributes -band [FileAttributes]::ReparsePoint)) { throw "Invalid input: $name" }
        $item
    }
    foreach ($name in 'src','tests','tools','docs','packaging') { Get-PublicBundleFiles (Join-Path $root $name) }
    Get-ChildItem -LiteralPath (Join-Path $root 'releases') -File -Filter '*.md' | Where-Object Name -ne 'LATEST.md'
)
New-VerifiedBundle $root "JerryWorkstation-$Version-source" $srcZip $sourceFiles $Force.IsPresent
