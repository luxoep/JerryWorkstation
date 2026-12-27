<#
.SYNOPSIS
Installs or uninstalls the portable build of Jerry Workstation under
%LOCALAPPDATA%\Programs\JerryWorkstation with Start Menu and Desktop shortcuts
matching the app's AppUserModelID and Brand icon (no administrator privileges required).
.EXAMPLE
.\Install-Portable.ps1
# Uninstall application files and shortcuts (preserves user data):
.\Install-Portable.ps1 -Uninstall
#>
[CmdletBinding()]
param(
    [string] $ZipPath,
    [string] $InstallDir = "$env:LOCALAPPDATA\Programs\JerryWorkstation",
    [switch] $NoDesktopShortcut,
    [switch] $NoStartMenu,
    [switch] $Uninstall
)
$ErrorActionPreference = 'Stop'

$appName = 'Jerry Workstation'
$appUserModelId = 'JerryWorkstation.Professional'
$appDescription = 'Jerry Workstation Professional'
$InstallDir = [IO.Path]::GetFullPath($InstallDir).TrimEnd('\')
$startMenuShortcut = Join-Path ([Environment]::GetFolderPath('Programs')) "$appName.lnk"
$desktopShortcut = Join-Path ([Environment]::GetFolderPath('Desktop')) "$appName.lnk"
$dataDir = Join-Path $env:LOCALAPPDATA 'JerryWorkstation'

function Get-PayloadFingerprint([string]$Folder) {
    $listing = [Collections.Generic.List[string]]::new()
    foreach ($item in Get-ChildItem -LiteralPath $Folder -Force -Recurse) {
        if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Unexpected link in installation folder. $($item.FullName)" }
        $relative = $item.FullName.Substring($Folder.Length + 1)
        if ($item.PSIsContainer) { $listing.Add("$relative\") }
        elseif ($relative -ne '.jerry-install.sha256') {
            $listing.Add("$relative $((Get-FileHash -LiteralPath $item.FullName -Algorithm SHA256).Hash)")
        }
    }
    $listing.Sort([StringComparer]::Ordinal)
    $sha = [Security.Cryptography.SHA256]::Create()
    try { return [BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes(($listing -join "|")))).Replace('-', '') }
    finally { $sha.Dispose() }
}

function Assert-InstallTarget {
    if (!$InstallDir -or $InstallDir.Length -le 3 -or $InstallDir -eq $dataDir) { throw 'Choose a dedicated installation folder.' }
    for ($dir = [IO.DirectoryInfo]::new($InstallDir); $dir; $dir = $dir.Parent) {
        if ($dir.Exists -and ($dir.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw "Unexpected link $($dir.FullName)" }
    }
    if (!(Test-Path -LiteralPath $InstallDir)) { return }
    if (!(Test-Path -LiteralPath $InstallDir -PathType Container)) { throw 'Choose a directory.' }
    if (!$Uninstall -and !(Get-ChildItem -LiteralPath $InstallDir -Force | Select-Object -First 1)) { return }
    foreach ($name in 'JerryWorkstation.exe','JerryWorkstation.dll','JerryWorkstation.Core.dll','JerryWorkstation.Storage.dll','Assets\Icons\Brand.ico') {
        if (!(Test-Path -LiteralPath (Join-Path $InstallDir $name) -PathType Leaf)) { throw "Not a complete installation. No files removed from $InstallDir." }
    }
    foreach ($proc in Get-Process -Name JerryWorkstation -ErrorAction SilentlyContinue) {
        if (!$proc.Path -or $proc.Path -eq (Join-Path $InstallDir 'JerryWorkstation.exe')) { throw 'Please save your project and exit Jerry Workstation before trying again.' }
    }
    $actual = Get-PayloadFingerprint $InstallDir
    $receipt = Join-Path $InstallDir '.jerry-install.sha256'
    # The official v2.4 payload predates receipts.
    $expected = '6174AC99C90D66D6B9507CFF5F57CE14A50F1758433F65979BFD7B549E771A41'
    if (Test-Path -LiteralPath $receipt -PathType Leaf) { $expected = [IO.File]::ReadAllText($receipt).Trim() }
    if ($actual -ne $expected) { throw "Unexpected or modified files in $InstallDir. Back them up and choose a separate directory." }
}

function Test-PortableShortcut([string]$Path) {
    if (!(Test-Path -LiteralPath $Path)) { return $false }
    $shell = New-Object -ComObject WScript.Shell
    $link = $shell.CreateShortcut($Path)
    try { return ($link.TargetPath -eq (Join-Path $InstallDir 'JerryWorkstation.exe')) }
    finally {
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($link)
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($shell)
    }
}

function Initialize-ShortcutHelper {
    if ('JerryWorkstation.Packaging.ShellShortcut' -as [type]) { return }
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace JerryWorkstation.Packaging
{
    public static class ShellShortcut
    {
        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        private struct PROPERTYKEY
        {
            public Guid fmtid;
            public uint pid;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROPVARIANT
        {
            public ushort vt;
            public ushort wReserved1;
            public ushort wReserved2;
            public ushort wReserved3;
            public IntPtr pwszVal;
            public IntPtr padding;
        }

        [ComImport]
        [Guid("00021401-0000-0000-C000-000000000046")]
        private class CShellLink
        {
        }

        [ComImport]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        [Guid("000214F9-0000-0000-C000-000000000046")]
        private interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cchMaxPath, IntPtr pfd, uint fFlags);
            void GetIDList(out IntPtr ppidl);
            void SetIDList(IntPtr pidl);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cchMaxName);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cchMaxPath);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cchMaxPath);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
            void GetHotkey(out ushort pwHotkey);
            void SetHotkey(ushort wHotkey);
            void GetShowCmd(out int piShowCmd);
            void SetShowCmd(int iShowCmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cchIconPath, out int piIcon);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, uint dwReserved);
            void Resolve(IntPtr hwnd, uint fFlags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
        }

        [ComImport]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
        private interface IPropertyStore
        {
            [PreserveSig] int GetCount(out uint cProps);
            [PreserveSig] int GetAt(uint iProp, out PROPERTYKEY pkey);
            [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT pv);
            [PreserveSig] int SetValue(ref PROPERTYKEY key, ref PROPVARIANT pv);
            [PreserveSig] int Commit();
        }

        [ComImport]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        [Guid("0000010b-0000-0000-C000-000000000046")]
        private interface IPersistFile
        {
            [PreserveSig] int GetClassID(out Guid pClassID);
            [PreserveSig] int IsDirty();
            [PreserveSig] int Load([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, uint dwMode);
            [PreserveSig] int Save([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, [MarshalAs(UnmanagedType.Bool)] bool fRemember);
            [PreserveSig] int SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string pszFileName);
            [PreserveSig] int GetCurFile([MarshalAs(UnmanagedType.LPWStr)] out string ppszFileName);
        }

        [DllImport("ole32.dll")]
        private static extern int PropVariantClear(ref PROPVARIANT pvar);

        public static void Create(
            string shortcutPath,
            string targetPath,
            string workingDirectory,
            string iconPath,
            int iconIndex,
            string description,
            string appUserModelId)
        {
            IShellLinkW link = (IShellLinkW)new CShellLink();
            try
            {
                link.SetPath(targetPath);
                link.SetWorkingDirectory(workingDirectory);
                link.SetIconLocation(iconPath, iconIndex);
                link.SetDescription(description);

                if (!string.IsNullOrEmpty(appUserModelId))
                {
                    IPropertyStore store = (IPropertyStore)link;
                    PROPERTYKEY key = new PROPERTYKEY
                    {
                        fmtid = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"),
                        pid = 5
                    };
                    PROPVARIANT pv = new PROPVARIANT
                    {
                        vt = 31, // VT_LPWSTR
                        pwszVal = Marshal.StringToCoTaskMemUni(appUserModelId)
                    };
                    try
                    {
                        Marshal.ThrowExceptionForHR(store.SetValue(ref key, ref pv));
                        Marshal.ThrowExceptionForHR(store.Commit());
                    }
                    finally
                    {
                        PropVariantClear(ref pv);
                    }
                }

                IPersistFile persist = (IPersistFile)link;
                Marshal.ThrowExceptionForHR(persist.Save(shortcutPath, true));
            }
            finally
            {
                Marshal.ReleaseComObject(link);
            }
        }
    }
}
'@
}

Write-Host ''
Write-Host 'Jerry Workstation Professional portable installer' -ForegroundColor Cyan
Assert-InstallTarget
if ($Uninstall) {
    if (Test-Path -LiteralPath $InstallDir) {
        Remove-Item -LiteralPath $InstallDir -Recurse -Force
        Write-Host "Removed program files from $InstallDir" -ForegroundColor Green
    }
    foreach ($linkPath in $startMenuShortcut, $desktopShortcut) {
        if (Test-PortableShortcut $linkPath) { Remove-Item -LiteralPath $linkPath -Force }
    }
    Write-Host "Your projects and preferences remain in $dataDir" -ForegroundColor Cyan
    return
}

$sourceFolder = $null
if ($ZipPath) {
    $ZipPath = (Resolve-Path -LiteralPath $ZipPath).Path
} else {
    $foundZip = Get-ChildItem -LiteralPath $PSScriptRoot -Filter 'JerryWorkstation-*-win-x64-portable.zip' -File |
        Sort-Object Name -Descending | Select-Object -First 1
    if ($foundZip) {
        $ZipPath = $foundZip.FullName
    } elseif (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'JerryWorkstation.exe')) {
        $sourceFolder = [IO.Path]::GetFullPath($PSScriptRoot).TrimEnd('\')
    } else {
        throw "Place the portable ZIP in $PSScriptRoot or specify -ZipPath."
    }
}

Write-Host "  Destination     : $InstallDir"
if ($ZipPath) {
    Write-Host "  Portable ZIP   : $ZipPath"
} else {
    Write-Host "  Source folder   : $sourceFolder"
}
Write-Host "  AppUserModel : $appUserModelId"
Write-Host ''

$skipFileReplace = ($null -ne $sourceFolder) -and ($sourceFolder.Equals($InstallDir, [StringComparison]::OrdinalIgnoreCase))
if (-not $skipFileReplace) {
    if ($sourceFolder -and $InstallDir.StartsWith($sourceFolder + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Choose a directory outside the source.' }

    $parentDir = Split-Path -Parent $InstallDir
    if (-not (Test-Path -LiteralPath $parentDir)) {
        [void][IO.Directory]::CreateDirectory($parentDir)
    }

    $stageDir = Join-Path $parentDir ('.JerryWorkstation-stage-' + [guid]::NewGuid().ToString('N'))
    $backupDir = Join-Path $parentDir ('.JerryWorkstation-old-' + [guid]::NewGuid().ToString('N'))
    [void][IO.Directory]::CreateDirectory($stageDir)
    try {
        if ($ZipPath) {
            Add-Type -AssemblyName System.IO.Compression.FileSystem
            [IO.Compression.ZipFile]::ExtractToDirectory($ZipPath, $stageDir)
        } else {
            Get-ChildItem -LiteralPath $sourceFolder -Force | Copy-Item -Destination $stageDir -Recurse -Force
        }

        $payloadRoot = $stageDir
        if (-not (Test-Path -LiteralPath (Join-Path $payloadRoot 'JerryWorkstation.exe'))) {
            $subDirs = @(Get-ChildItem -LiteralPath $stageDir -Directory)
            if ($subDirs.Count -eq 1 -and (Test-Path -LiteralPath (Join-Path $subDirs[0].FullName 'JerryWorkstation.exe'))) {
                $payloadRoot = $subDirs[0].FullName
            }
        }
        if (-not (Test-Path -LiteralPath (Join-Path $payloadRoot 'JerryWorkstation.exe'))) {
            throw 'The portable archive is missing JerryWorkstation.exe.'
        }

        foreach ($required in 'JerryWorkstation.dll','JerryWorkstation.Core.dll','JerryWorkstation.Storage.dll','Assets\Icons\Brand.ico') {
            if (!(Test-Path -LiteralPath (Join-Path $payloadRoot $required) -PathType Leaf)) { throw "Missing required file $required" }
        }
        $fingerprint = Get-PayloadFingerprint $payloadRoot
        [IO.File]::WriteAllText((Join-Path $payloadRoot '.jerry-install.sha256'), $fingerprint)
        Assert-InstallTarget
        $movedOld = $false
        if (Test-Path -LiteralPath $InstallDir) {
            [IO.Directory]::Move($InstallDir, $backupDir)
            $movedOld = $true
        }
        try {
            [IO.Directory]::Move($payloadRoot, $InstallDir)
        } catch {
            if ($movedOld -and -not (Test-Path -LiteralPath $InstallDir) -and (Test-Path -LiteralPath $backupDir)) {
                [IO.Directory]::Move($backupDir, $InstallDir)
            }
            throw
        }
        if ($movedOld -and (Test-Path -LiteralPath $backupDir)) {
            Remove-Item -LiteralPath $backupDir -Recurse -Force
        }
    } finally {
        if (Test-Path -LiteralPath $stageDir) {
            Remove-Item -LiteralPath $stageDir -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}

$exePath = Join-Path $InstallDir 'JerryWorkstation.exe'
$iconPath = Join-Path $InstallDir 'Assets\Icons\Brand.ico'
if (-not (Test-Path -LiteralPath $exePath)) {
    throw "Missing executable: $exePath"
}

if ((Test-Path -LiteralPath $desktopShortcut) -and !(Test-PortableShortcut $desktopShortcut)) {
    $NoDesktopShortcut = $true
    Write-Warning "Kept a desktop shortcut to another installation."
}
if ((Test-Path -LiteralPath $startMenuShortcut) -and !(Test-PortableShortcut $startMenuShortcut)) {
    $NoStartMenu = $true
    Write-Warning "Kept a Start menu shortcut to another installation."
}
if (-not $NoStartMenu -or -not $NoDesktopShortcut) {
    Initialize-ShortcutHelper
}

if (-not $NoStartMenu) {
    $programsDir = Split-Path -Parent $startMenuShortcut
    if (-not (Test-Path -LiteralPath $programsDir)) {
        [void][IO.Directory]::CreateDirectory($programsDir)
    }
    [JerryWorkstation.Packaging.ShellShortcut]::Create(
        $startMenuShortcut,
        $exePath,
        $InstallDir,
        $iconPath,
        0,
        $appDescription,
        $appUserModelId
    )
}

if (-not $NoDesktopShortcut) {
    $desktopDir = Split-Path -Parent $desktopShortcut
    if (-not (Test-Path -LiteralPath $desktopDir)) {
        [void][IO.Directory]::CreateDirectory($desktopDir)
    }
    [JerryWorkstation.Packaging.ShellShortcut]::Create(
        $desktopShortcut,
        $exePath,
        $InstallDir,
        $iconPath,
        0,
        $appDescription,
        $appUserModelId
    )
}

Write-Host 'Installation complete.' -ForegroundColor Green
Write-Host "  Installed at     : $InstallDir"
if (-not $NoStartMenu) {
    Write-Host "  Start menu     : $startMenuShortcut" -ForegroundColor Green
}
if (-not $NoDesktopShortcut) {
    Write-Host "  Desktop : $desktopShortcut" -ForegroundColor Green
}
Write-Host "  Data     : $dataDir (preserved across upgrades)" -ForegroundColor Cyan
