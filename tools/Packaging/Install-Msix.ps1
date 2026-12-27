<#
.SYNOPSIS
Interactive helper to verify, trust (LocalMachine\TrustedPeople), and install or uninstall
a self-signed Jerry Workstation MSIX package on a Windows 11 x64 test machine.
.EXAMPLE
# Run in an elevated PowerShell window:
.\Install-Msix.ps1
# Uninstall package and optionally remove the test certificate:
.\Install-Msix.ps1 -Uninstall -RemoveCert
#>
[CmdletBinding()]
param(
    [string] $Package,
    [string] $Certificate,
    [switch] $NoDesktopShortcut,
    [switch] $Uninstall,
    [switch] $RemoveCert
)
$ErrorActionPreference = 'Stop'

function Test-MsixShortcut([string]$Path) {
    if (!(Test-Path -LiteralPath $Path -PathType Leaf)) { return $false }
    $shell = New-Object -ComObject WScript.Shell
    $link = $shell.CreateShortcut($Path)
    try {
        return ($link.TargetPath -eq (Join-Path $env:WINDIR 'explorer.exe') -and $link.Arguments -eq 'shell:AppsFolder\JerryWorkstation_jvymgfzchnqr2!Professional')
    } finally {
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($link)
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($shell)
    }
}

$desktopShortcutPath = Join-Path ([Environment]::GetFolderPath('Desktop')) 'Jerry Workstation (MSIX).lnk'

if (-not $Package) {
    $found = Get-ChildItem -LiteralPath $PSScriptRoot -Filter 'JerryWorkstation-*-x64.msix' |
        Sort-Object Name -Descending | Select-Object -First 1
    if (-not $found) { throw "No JerryWorkstation-*-x64.msix found in $PSScriptRoot." }
    $Package = $found.FullName
}
$Package = (Resolve-Path -LiteralPath $Package).Path
if (-not $Certificate) { $Certificate = [IO.Path]::ChangeExtension($Package, 'cer') }
$Certificate = (Resolve-Path -LiteralPath $Certificate).Path

$cert = [Security.Cryptography.X509Certificates.X509Certificate2]::new($Certificate)
$cerHash = (Get-FileHash -LiteralPath $Certificate -Algorithm SHA256).Hash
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
    $installed = Get-AppxPackage -Name 'JerryWorkstation' -ErrorAction SilentlyContinue
    if ($installed) {
        $installed | Remove-AppxPackage
        Write-Host "Uninstalled: $($installed.PackageFullName)" -ForegroundColor Green
    } else {
        Write-Host 'This user has no installed package.' -ForegroundColor Yellow
    }
    if (Test-MsixShortcut $desktopShortcutPath) {
        Remove-Item -LiteralPath $desktopShortcutPath -Force
        Write-Host "Removed desktop shortcut: $desktopShortcutPath" -ForegroundColor Green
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

$trusted = Get-ChildItem Cert:\LocalMachine\TrustedPeople -ErrorAction SilentlyContinue |
    Where-Object Thumbprint -eq $cert.Thumbprint
if (-not $trusted) {
    Write-Host 'The test certificate is not in LocalMachine\TrustedPeople.' -ForegroundColor Yellow
    Write-Host 'Importing this certificate affects all users and other full-trust packages signed by the same certificate. It will only be added to Trusted People.'
    if (-not $isAdmin) {
        Write-Host ''
        Write-Host 'Run this installer again in an elevated PowerShell session.' -ForegroundColor Red
        exit 1
    }
    $confirm = Read-Host 'Verify the SHA-256 fingerprint independently. Type YES to import into LocalMachine\TrustedPeople and install'
    if ($confirm -cne 'YES') {
        Write-Host 'Canceled. No changes were made.' -ForegroundColor Yellow
        return
    }
    Import-Certificate -FilePath $Certificate -CertStoreLocation 'Cert:\LocalMachine\TrustedPeople' | Out-Null
    Write-Host 'Certificate imported into LocalMachine\TrustedPeople.' -ForegroundColor Green
} else {
    Write-Host 'The certificate is already in LocalMachine\TrustedPeople.' -ForegroundColor Green
}

Add-AppxPackage -Path $Package
$pkg = Get-AppxPackage -Name 'JerryWorkstation'
if (-not $pkg) {
    throw 'Could not locate the package after installation.'
}
$appId = "$($pkg.PackageFamilyName)!Professional"
$startApp = Get-StartApps | Where-Object { $_.AppID -eq $appId } | Select-Object -First 1

if ((Test-Path -LiteralPath $desktopShortcutPath) -and !(Test-MsixShortcut $desktopShortcutPath)) {
    Write-Warning "Kept the existing desktop shortcut for another application."
    $NoDesktopShortcut = $true
}
if (-not $NoDesktopShortcut) {
    $shell = $null
    $shortcut = $null
    try {
        $shell = New-Object -ComObject WScript.Shell
        $shortcut = $shell.CreateShortcut($desktopShortcutPath)
        $shortcut.TargetPath = Join-Path $env:WINDIR 'explorer.exe'
        $shortcut.Arguments = "shell:AppsFolder\$appId"
        $shortcut.IconLocation = "$(Join-Path $pkg.InstallLocation 'Assets\Icons\Brand.ico'),0"
        $shortcut.Description = 'Jerry Workstation Professional (MSIX)'
        $shortcut.Save()
    } finally {
        if ($shortcut) { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($shortcut) }
        if ($shell) { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($shell) }
    }
}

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
