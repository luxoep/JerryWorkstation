#requires -Version 7.2
[CmdletBinding()]
param(
    [string] $Package,
    [string] $Certificate
)
$ErrorActionPreference = 'Stop'
if (-not $Package) {
    $root = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..\..')).FullName
    $meta = Get-Content -LiteralPath (Join-Path $root 'version.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    $Package = Join-Path $root "releases\v$($meta.version)\installer\JerryWorkstation-$($meta.msixVersion)-x64.msix"
}
$Package = (Resolve-Path -LiteralPath $Package).Path
if (-not $Certificate) { $Certificate = [IO.Path]::ChangeExtension($Package, 'cer') }
$Certificate = (Resolve-Path -LiteralPath $Certificate).Path
$cert = [Security.Cryptography.X509Certificates.X509Certificate2]::new($Certificate)
if ($cert.HasPrivateKey -or $cert.Subject -cne 'CN=Jerry Workstation' -or
    $cert.Extensions['2.5.29.37'].EnhancedKeyUsages.Value -notcontains '1.3.6.1.5.5.7.3.3' -or
    $cert.Extensions['2.5.29.19'].CertificateAuthority) { throw 'Unexpected signing certificate.' }

function Read-PackageEntry([string]$Name) {
    $stream = $zip.GetEntry($Name).Open()
    $buffer = [IO.MemoryStream]::new()
    try { $stream.CopyTo($buffer); return ,$buffer.ToArray() }
    finally { $stream.Dispose(); $buffer.Dispose() }
}

$zip = [IO.Compression.ZipFile]::OpenRead($Package)
try {
    $signature = Read-PackageEntry 'AppxSignature.p7x'
    if ([Text.Encoding]::ASCII.GetString($signature, 0, 4) -cne 'PKCX') { throw 'Unexpected signature format.' }
    $cms = [Security.Cryptography.Pkcs.SignedCms]::new()
    $cms.Decode([byte[]]$signature[4..($signature.Length - 1)])
    # Check the CMS signature against the included public key, separately from OS trust.
    $cms.CheckSignature($true)
    if ($cms.SignerInfos.Count -ne 1 -or
        [Convert]::ToBase64String($cms.SignerInfos[0].Certificate.RawData) -cne [Convert]::ToBase64String($cert.RawData)) {
        throw 'Signer does not match the accompanying certificate.'
    }

    # Decode the signed SpcIndirectDataContent. The final three records for this
    # SHA-256 package authenticate the content types, block map and code catalog.
    $der = [System.Formats.Asn1.AsnReader]::new([ReadOnlyMemory[byte]]::new($cms.ContentInfo.Content), 'DER')
    $body = $der.ReadSequence()
    $null = $body.ReadSequence()
    $digest = $body.ReadSequence()
    if ($digest.ReadSequence().ReadObjectIdentifier() -ne '2.16.840.1.101.3.4.2.1') { throw 'Expected SHA-256.' }
    $hashes = $digest.ReadOctetString()
    if ($hashes.Length -ne 184 -or [Text.Encoding]::ASCII.GetString($hashes, 0, 4) -cne 'APPX') {
        throw 'Unexpected MSIX digest.'
    }
    $offset = 76
    $parts = [ordered]@{ AXCT='[Content_Types].xml'; AXBM='AppxBlockMap.xml'; AXCI='AppxMetadata/CodeIntegrity.cat' }
    foreach ($tag in $parts.Keys) {
        $bytes = Read-PackageEntry $parts[$tag]
        $hash = [Security.Cryptography.SHA256]::HashData($bytes)
        if ([Text.Encoding]::ASCII.GetString($hashes, $offset, 4) -cne $tag -or
            [Convert]::ToHexString($hashes, ($offset + 4), 32) -cne [Convert]::ToHexString($hash)) {
            throw "Signed hash mismatch for $tag."
        }
        $offset += 36
    }

    # Verify each uncompressed 64 KiB block, including the manifest and logos.
    $map = [xml]::new()
    $map.Load($zip.GetEntry('AppxBlockMap.xml').Open())
    $seen = @{}
    $blockCount = 0
    $buffer = [byte[]]::new(65536)
    $sha = [Security.Cryptography.SHA256]::Create()
    foreach ($file in $map.BlockMap.File) {
        $path = $file.Name.Replace('\','/')
        $seen.Add($path, $true)
        $entry = $zip.GetEntry($path)
        if (-not $entry -or $entry.Length -ne [long]$file.Size -or $path -match '\.(pfx|p12|key|pem|sqlite3?|db)$|(^|/)settings\.json$') {
            throw "Missing or unexpected payload: $path"
        }
        $stream = $entry.Open()
        try {
            foreach ($block in $file.Block) {
                $size = 0
                while ($size -lt $buffer.Length) {
                    $read = $stream.Read($buffer, $size, ($buffer.Length - $size))
                    if (-not $read) { break }
                    $size += $read
                }
                if ([Convert]::ToBase64String($sha.ComputeHash($buffer, 0, $size)) -cne $block.Hash) {
                    throw "Block hash mismatch: $path"
                }
                $blockCount++
            }
            if ($stream.ReadByte() -ne -1) { throw "Unverified trailing bytes: $path" }
        } finally { $stream.Dispose() }
    }
    $sha.Dispose()
    if ($zip.Entries.Count -ne ($seen.Count + 4)) { throw 'Unexpected package entries.' }
    foreach ($required in 'JerryWorkstation.exe','JerryWorkstation.dll','App.xbf','MainWindow.xbf','resources.pri',
        'Assets/StoreLogo.png','Assets/Square44x44Logo.png','Assets/Square150x150Logo.png',
        'coreclr.dll','Microsoft.UI.Xaml.dll','e_sqlite3.dll','AppxManifest.xml') {
        if (-not $seen.ContainsKey($required)) { throw "Missing required file: $required" }
    }
    $manifest = [xml]::new()
    $manifest.Load($zip.GetEntry('AppxManifest.xml').Open())
    $identity = $manifest.Package.Identity
    if ($identity.Publisher -cne $cert.Subject -or $identity.ProcessorArchitecture -cne 'x64' -or
        $identity.Name -cne 'JerryWorkstation' -or $manifest.Package.Applications.Application.Executable -cne 'JerryWorkstation.exe') {
        throw 'Unexpected application identity.'
    }
    $chain = [Security.Cryptography.X509Certificates.X509Chain]::new()
    $chain.ChainPolicy.RevocationMode = 'NoCheck'
    $chain.ChainPolicy.DisableCertificateDownloads = $true
    $chainValid = $chain.Build($cert)
    $chainStatus = $chain.ChainStatus.Status -join ', '
    $chain.Dispose()
    [pscustomobject]@{
        Name = $identity.Name
        Version = $identity.Version
        Architecture = $identity.ProcessorArchitecture
        FilesVerified = $seen.Count
        BlocksVerified = $blockCount
        WinRtRegistrations = $manifest.Package.Extensions.Extension.Count
        Publisher = $cert.Subject
        Thumbprint = $cert.Thumbprint
        CertificateSHA256 = (Get-FileHash -LiteralPath $Certificate).Hash
        PackageSHA256 = (Get-FileHash -LiteralPath $Package).Hash
        SignatureMatches = $true
        ExpiresUtc = $cert.NotAfter.ToUniversalTime().ToString('o')
        OfflineChainValid = $chainValid
        OfflineChainStatus = $chainStatus
    }
} finally { $zip.Dispose() }
