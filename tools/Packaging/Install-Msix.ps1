<#
.SYNOPSIS
Interactive helper to verify, trust (LocalMachine\TrustedPeople), and install or uninstall
a self-signed Jerry Workstation MSIX package on Windows 11 x64.
.EXAMPLE
# Verify without making changes:
.\Install-Msix.ps1 -VerifyOnly
# Run as Administrator only for first-time machine trust:
.\Install-Msix.ps1
# Uninstall the package and optionally remove its certificate:
.\Install-Msix.ps1 -Uninstall -RemoveCert
#>
[CmdletBinding()]
param(
    [string] $Package,
    [string] $Certificate,
    [switch] $NoDesktopShortcut,
    [switch] $Uninstall,
    [switch] $RemoveCert,
    [switch] $VerifyOnly
)
$ErrorActionPreference = 'Stop'
if ($VerifyOnly -and ($Uninstall -or $RemoveCert)) { throw 'Verification cannot be combined with removal.' }
if ($RemoveCert -and !$Uninstall) { throw 'Use -RemoveCert only with -Uninstall.' }
$family = 'JerryWorkstation_jvymgfzchnqr2'
$appId = "$family!Professional"
$desktop = [Environment]::GetFolderPath('Desktop')
$desktopShortcutPath = Join-Path $desktop 'Jerry Workstation.lnk'
$legacyShortcutPath = Join-Path $desktop 'Jerry Workstation (MSIX).lnk'
$startShortcutPath = Join-Path ([Environment]::GetFolderPath('Programs')) 'Jerry Workstation.lnk'

function Test-JerryShortcut([string]$Path, [switch]$LegacyExe) {
    if (!(Test-Path -LiteralPath $Path -PathType Leaf)) { return $false }
    if ((Get-Item -LiteralPath $Path -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { return $false }
    $shell = New-Object -ComObject WScript.Shell
    $link = $shell.CreateShortcut($Path)
    try {
        if ($LegacyExe) {
            return (!$link.Arguments -and $link.TargetPath -eq (Join-Path $env:LOCALAPPDATA 'Programs\JerryWorkstation\JerryWorkstation.exe'))
        }
        return ($link.TargetPath -eq (Join-Path $env:WINDIR 'explorer.exe') -and $link.Arguments -eq "shell:AppsFolder\$appId")
    } finally {
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($link)
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($shell)
    }
}

function Get-JerryPackage {
    Get-AppxPackage -Name JerryWorkstation | Where-Object {
        $_.PackageFamilyName -ceq $family -and $_.Publisher -ceq 'CN=Jerry Workstation'
    }
}

if (-not $Package) {
    $found = Get-ChildItem -LiteralPath $PSScriptRoot -Filter 'JerryWorkstation-*-x64.msix' -File |
        Where-Object BaseName -Match '^JerryWorkstation-\d+\.\d+\.\d+\.\d+-x64$' |
        Sort-Object { [version]$_.BaseName.Split('-')[1] } -Descending | Select-Object -First 1
    if (-not $found) { throw "No JerryWorkstation-*-x64.msix found in $PSScriptRoot." }
    $Package = $found.FullName
}
$Package = (Resolve-Path -LiteralPath $Package).Path
if (-not $Certificate) { $Certificate = [IO.Path]::ChangeExtension($Package, 'cer') }
$Certificate = (Resolve-Path -LiteralPath $Certificate).Path

if ([IO.Path]::GetExtension($Package) -ne '.msix' -or [IO.Path]::GetExtension($Certificate) -ne '.cer' -or
    [Security.Cryptography.X509Certificates.X509Certificate2]::GetCertContentType($Certificate) -ne 'Cert') {
    throw 'Select an MSIX package and its public CER certificate.'
}
$cert = [Security.Cryptography.X509Certificates.X509Certificate2]::new($Certificate)
if ($cert.HasPrivateKey -or $cert.Subject -cne 'CN=Jerry Workstation' -or $cert.Issuer -cne $cert.Subject -or
    $cert.Extensions['2.5.29.37'].EnhancedKeyUsages.Count -ne 1 -or
    $cert.Extensions['2.5.29.37'].EnhancedKeyUsages.Value -notcontains '1.3.6.1.5.5.7.3.3' -or
    $cert.Extensions['2.5.29.15'].KeyUsages -ne 'DigitalSignature' -or
    $cert.Extensions['2.5.29.19'].CertificateAuthority -ne $false) { throw 'Unexpected signing certificate.' }
if (!$Uninstall -and ($cert.NotBefore -gt (Get-Date) -or $cert.NotAfter -lt (Get-Date))) {
    throw 'The signing certificate is outside its validity period.'
}

# Check the embedded signer independently of Windows trust before offering to import anything.
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Security
$zip = [IO.Compression.ZipFile]::OpenRead($Package)
try {
    $entry = $zip.GetEntry('AppxSignature.p7x')
    if (!$entry -or $entry.Length -gt 1MB) { throw 'Missing or invalid MSIX signature.' }
    $reader = [IO.BinaryReader]::new($entry.Open())
    try {
        if ([Text.Encoding]::ASCII.GetString($reader.ReadBytes(4)) -cne 'PKCX') { throw 'Invalid MSIX signature header.' }
        $cms = [Security.Cryptography.Pkcs.SignedCms]::new()
        $cms.Decode($reader.ReadBytes($entry.Length - 4))
        $cms.CheckSignature($true)
    } finally { $reader.Dispose() }
    if ($cms.SignerInfos.Count -ne 1 -or
        [Convert]::ToBase64String($cms.SignerInfos[0].Certificate.RawData) -cne [Convert]::ToBase64String($cert.RawData)) {
        throw 'The package signer does not match the supplied public certificate.'
    }
    $manifest = [xml]::new()
    $manifest.XmlResolver = $null
    $stream = $zip.GetEntry('AppxManifest.xml').Open()
    try { $manifest.Load($stream) } finally { $stream.Dispose() }
    $identity = $manifest.Package.Identity
    $application = $manifest.Package.Applications.Application
    if ($identity.Name -cne 'JerryWorkstation' -or $identity.Publisher -cne $cert.Subject -or
        $identity.ProcessorArchitecture -cne 'x64' -or @($application).Count -ne 1 -or
        $application.Id -cne 'Professional' -or $application.Executable -cne 'JerryWorkstation.exe') {
        throw 'Unexpected MSIX identity or application.'
    }
    $version = [version]$identity.Version
} finally { $zip.Dispose() }
$cerHash = (Get-FileHash -InputStream ([IO.MemoryStream]::new($cert.RawData)) -Algorithm SHA256).Hash
if ($cerHash -ne (Get-FileHash -LiteralPath $Certificate -Algorithm SHA256).Hash) {
    throw 'Expected the original DER public certificate.'
}
$pkgHash = (Get-FileHash -LiteralPath $Package -Algorithm SHA256).Hash
$principal = [Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
$isAdmin = $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

Write-Host ''
Write-Host 'Jerry Workstation self-signed MSIX installer' -ForegroundColor Cyan
Write-Host "  Package       : $Package"
Write-Host "  Package SHA-256   : $pkgHash"
Write-Host "  Subject     : $($cert.Subject)"
Write-Host "  Thumbprint     : $($cert.Thumbprint)"
Write-Host "  Certificate SHA-256 : $cerHash"
Write-Host "  Expires     : $($cert.NotAfter.ToUniversalTime().ToString('yyyy-MM-dd HH:mm:ss')) UTC"
Write-Host ''

if ($Uninstall) {
    $installed = Get-JerryPackage
    if ($installed) {
        $installed | Remove-AppxPackage
        Write-Host "Uninstalled: $($installed.PackageFullName)" -ForegroundColor Green
    } else {
        Write-Host 'This user has no installed package.' -ForegroundColor Yellow
    }
    foreach ($path in $desktopShortcutPath, $legacyShortcutPath) {
        if (Test-JerryShortcut $path) {
            Remove-Item -LiteralPath $path
            Write-Host "Removed desktop shortcut: $path" -ForegroundColor Green
        }
    }
    if ($RemoveCert) {
        if (-not $isAdmin) { throw 'Run PowerShell as Administrator to remove the certificate.' }
        $existing = Get-ChildItem Cert:\LocalMachine\TrustedPeople | Where-Object Thumbprint -eq $cert.Thumbprint
        if ($existing) {
            $existing | Remove-Item
            Write-Host "Removed $($cert.Thumbprint) from LocalMachine\TrustedPeople." -ForegroundColor Green
        } else {
            Write-Host 'LocalMachine\TrustedPeople does not contain this certificate.' -ForegroundColor Yellow
        }
    }
    return
}

$trusted = Get-ChildItem Cert:\LocalMachine\TrustedPeople |
    Where-Object Thumbprint -eq $cert.Thumbprint
$signature = Get-AuthenticodeSignature -LiteralPath $Package
if ($signature.SignerCertificate -and $signature.SignerCertificate.Thumbprint -ne $cert.Thumbprint) {
    throw 'Windows identified a different signer for this file.'
}
if ($signature.Status -ne 'Valid' -and ($trusted -or $signature.Status -notin 'UnknownError','NotTrusted')) {
    throw "Windows signature verification failed: $($signature.StatusMessage)"
}
if ($VerifyOnly) {
    Write-Host "MSIX $version identity and signer verified. Windows signature status: $($signature.Status)."
    if (!$trusted) { Write-Warning 'This certificate is not yet trusted in LocalMachine\TrustedPeople.' }
    return
}
if (-not $trusted) {
    Write-Host 'The signing certificate is not in LocalMachine\TrustedPeople.' -ForegroundColor Yellow
    Write-Host 'Importing this certificate affects all users and other full-trust packages signed by the same certificate. It will only be added to Trusted People.'
    if (-not $isAdmin) {
        Write-Host ''
        Write-Host 'Run this installer again in an elevated PowerShell session.' -ForegroundColor Red
        throw 'Administrator rights are required to add machine trust.'
    }
    $confirm = Read-Host 'Verify the SHA-256 fingerprint independently. Type YES to import into LocalMachine\TrustedPeople and install'
    if ($confirm -cne 'YES') {
        Write-Host 'Canceled. No changes were made.' -ForegroundColor Yellow
        return
    }
    # Use the verified in-memory certificate, never a second read of a mutable CER file.
    $store = [Security.Cryptography.X509Certificates.X509Store]::new('TrustedPeople', 'LocalMachine')
    try {
        $store.Open('ReadWrite')
        $store.Add($cert)
        try {
            $signature = Get-AuthenticodeSignature -LiteralPath $Package
            if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Thumbprint -ne $cert.Thumbprint -or
                (Get-FileHash -LiteralPath $Package -Algorithm SHA256).Hash -ne $pkgHash) {
                throw 'Windows could not verify the MSIX signature after trust. Reverting certificate import.'
            }
        } catch {
            $store.Remove($cert)
            throw
        }
    } finally { $store.Close() }
    Write-Host 'Certificate imported into LocalMachine\TrustedPeople.' -ForegroundColor Green
} else {
    Write-Host 'The certificate is already in LocalMachine\TrustedPeople.' -ForegroundColor Green
}

if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Thumbprint -ne $cert.Thumbprint -or
    (Get-FileHash -LiteralPath $Package -Algorithm SHA256).Hash -ne $pkgHash) {
    throw 'Windows could not verify the package and its expected signer. Installation stopped.'
}
Add-AppxPackage -Path $Package
$pkg = Get-JerryPackage
if (!$pkg -or [version]$pkg.Version -ne $version -or $pkg.Architecture -ne 'X64' -or $pkg.Status -ne 'Ok') {
    throw 'Windows did not register the expected Jerry Workstation version and identity.'
}
$startApp = Get-StartApps | Where-Object { $_.AppID -eq $appId } | Select-Object -First 1

if ((Test-Path -LiteralPath $desktopShortcutPath) -and !(Test-JerryShortcut $desktopShortcutPath) -and
    !(Test-JerryShortcut $desktopShortcutPath -LegacyExe)) {
    Write-Warning "Kept the existing desktop shortcut for another application."
    $NoDesktopShortcut = $true
}
if (-not $NoDesktopShortcut) {
    $shell = $null
    $shortcut = $null
    # Start with a fresh link to avoid inheriting the old executable's AppUserModelID.
    $temporaryLink = Join-Path $desktop ("JerryWorkstation-" + [guid]::NewGuid().ToString('N') + '.lnk')
    try {
        $shell = New-Object -ComObject WScript.Shell
        $shortcut = $shell.CreateShortcut($temporaryLink)
        $shortcut.TargetPath = Join-Path $env:WINDIR 'explorer.exe'
        $shortcut.Arguments = "shell:AppsFolder\$appId"
        $shortcut.IconLocation = "$(Join-Path $pkg.InstallLocation 'Assets\Icons\Brand.ico'),0"
        $shortcut.Description = 'Jerry Workstation Professional'
        $shortcut.Save()
        if (!(Test-JerryShortcut $temporaryLink)) { throw 'Failed to verify the new desktop shortcut.' }
        if (Test-Path -LiteralPath $desktopShortcutPath) {
            if (!(Test-JerryShortcut $desktopShortcutPath) -and !(Test-JerryShortcut $desktopShortcutPath -LegacyExe)) {
                throw 'The desktop shortcut changed. Kept the existing link.'
            }
            [IO.File]::Replace($temporaryLink, $desktopShortcutPath, [System.Management.Automation.Language.NullString]::Value)
        } else {
            [IO.File]::Move($temporaryLink, $desktopShortcutPath)
        }
        if (Test-JerryShortcut $legacyShortcutPath) { Remove-Item -LiteralPath $legacyShortcutPath }
    } finally {
        if ($shortcut) { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($shortcut) }
        if ($shell) { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($shell) }
        if (Test-Path -LiteralPath $temporaryLink) { Remove-Item -LiteralPath $temporaryLink }
    }
}
if (Test-JerryShortcut $startShortcutPath -LegacyExe) { Remove-Item -LiteralPath $startShortcutPath }

Write-Host ''
Write-Host "Installed: $($pkg.PackageFullName)" -ForegroundColor Green
Write-Host "Installation folder: $($pkg.InstallLocation)"
Write-Host "Data folder: %LOCALAPPDATA%\Packages\$($pkg.PackageFamilyName)\LocalState"
if ($startApp) {
    Write-Host "Start menu entry `"$($startApp.Name)`" ($($startApp.AppID))" -ForegroundColor Green
} else {
    Write-Host "App deployed ($appId). Allow a few seconds for the Start menu to refresh." -ForegroundColor Yellow
}
if (-not $NoDesktopShortcut) {
    Write-Host "Desktop shortcut: $desktopShortcutPath" -ForegroundColor Green
}
