#requires -Version 7.2
[CmdletBinding()]
param(
    [string] $PublishDirectory,
    [string] $OutputDirectory,
    [string] $Version,
    [string] $MsixVersion,
    [string] $SdkBin
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$root = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..\..')).FullName
$meta = Get-Content -LiteralPath (Join-Path $root 'version.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if (-not $Version) { $Version = $meta.version }
if (-not $MsixVersion) { $MsixVersion = $meta.msixVersion }
if (-not $PublishDirectory) { $PublishDirectory = Join-Path $root 'artifacts\publish\win-x64' }
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $root "releases\v$Version\installer" }

$source = (Get-Item -LiteralPath $PublishDirectory).FullName
$dest = [IO.Directory]::CreateDirectory($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)).FullName
if ($dest -eq $source -or $dest.StartsWith("$source\", [StringComparison]::OrdinalIgnoreCase)) {
    throw 'OutputDirectory must be outside the publish folder.'
}
if (-not $SdkBin) {
    $kits = (Get-ItemProperty 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows Kits\Installed Roots').KitsRoot10
    $SdkBin = Get-ChildItem "$kits\bin" -Directory -Filter '10.*' |
        Sort-Object { [version]$_.Name } -Descending |
        ForEach-Object { Join-Path $_.FullName 'x64' } |
        Where-Object { (Test-Path "$_\makeappx.exe") -and (Test-Path "$_\signtool.exe") } |
        Select-Object -First 1
}
if (-not $SdkBin) { throw 'Install Windows SDK x64 tools or pass -SdkBin.' }

$manifest = [xml]::new()
$manifest.Load((Resolve-Path "$root\packaging\AppxManifest.xml").Path)
$identity = $manifest.Package.Identity
$identity.Version = $MsixVersion
$name = "$($identity.Name)-$($identity.Version)-$($identity.ProcessorArchitecture)"
$work = Join-Path $dest ('.msix-' + [guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $work
try {
    # Use a mapping file so that packaging never modifies the portable build.
    $files = @{}
    foreach ($item in Get-ChildItem -LiteralPath $source -Recurse -File -Force) {
        $relative = [IO.Path]::GetRelativePath($source, $item.FullName)
        if ($item.Extension -notin '.exe','.dll','.xbf','.winmd','.pri','.mui','.svg','.ico','.png','.html','.json' -or
            ($item.Extension -eq '.json' -and $relative -notmatch '^(JerryWorkstation\.(deps|runtimeconfig)|workloads(\.\w+)?)\.json$')) {
            throw "Unexpected file in publish folder. Check the build output before signing: $relative"
        }
        $files.Add($relative, $item.FullName)
    }
    $files.Add('resources.pri', $files['JerryWorkstation.pri'])
    foreach ($required in 'JerryWorkstation.exe','JerryWorkstation.dll','App.xbf','MainWindow.xbf',
        'resources.pri','coreclr.dll','e_sqlite3.dll','Microsoft.UI.Xaml.dll','Assets\Icons\Brand.ico') {
        if (-not $files[$required]) { throw "Incomplete self-contained publish: $required" }
    }

    # Get WinRT registration metadata from exactly the runtime used by this build.
    $deps = Get-Content -LiteralPath $files['JerryWorkstation.deps.json'] -Raw | ConvertFrom-Json -AsHashtable
    if ($deps.runtimeTarget.name -notlike '*/win-x64') { throw 'Expected win-x64 publish.' }
    $sdk = $deps.libraries.Keys -match '^Microsoft\.WindowsAppSDK/([\d.]+)$'
    if (@($sdk).Count -ne 1) { throw 'Expected one Windows App SDK version.' }
    $sdkVer = ($sdk -split '/')[1]
    $cache = $env:NUGET_PACKAGES ?? "$HOME\.nuget\packages"
    $runtime = Get-ChildItem "$cache\microsoft.windowsappsdk.runtime\$sdkVer\tools\Msix\win10-x64" -File |
        Where-Object Name -Match '^Microsoft\.WindowsAppRuntime\.[\d.]+\.msix$'
    if (@($runtime).Count -ne 1) { throw "Cannot identify the Windows App Runtime package $sdkVer." }
    $zip = [IO.Compression.ZipFile]::OpenRead($runtime.FullName)
    try {
        $metadata = [xml]::new()
        $metadata.Load($zip.GetEntry('AppxManifest.xml').Open())
        foreach ($ext in $metadata.Package.Extensions.Extension) {
            if ($ext.Category -notin 'windows.activatableClass.inProcessServer','windows.activatableClass.proxyStub') { continue }
            $library = $ext.InProcessServer.Path ?? $ext.ProxyStub.Path
            if (-not $files[$library]) { throw "Missing WinRT server: $library" }
            $null = $manifest.Package.Extensions.AppendChild($manifest.ImportNode($ext, $true))
        }
    } finally { $zip.Dispose() }
    $files.Add('AppxManifest.xml', "$work\AppxManifest.xml")
    $manifest.Save($files['AppxManifest.xml'])

    # Use the largest frame of the same ICO used by the desktop app with high-quality resampling.
    Add-Type -AssemblyName System.Drawing.Common
    $icon = [Drawing.Icon]::new($files['Assets\Icons\Brand.ico'], 256, 256)
    $brand = $icon.ToBitmap()
    try {
        $logos = [ordered]@{
            'Square44x44Logo'                           = 44
            'Square44x44Logo.scale-200'                 = 88
            'Square44x44Logo.targetsize-16_altform-unplated'  = 16
            'Square44x44Logo.targetsize-24_altform-unplated'  = 24
            'Square44x44Logo.targetsize-32_altform-unplated'  = 32
            'Square44x44Logo.targetsize-48_altform-unplated'  = 48
            'Square44x44Logo.targetsize-256_altform-unplated' = 256
            'Square150x150Logo'                         = 150
            'Square150x150Logo.scale-200'               = 300
            'StoreLogo'                                 = 50
            'StoreLogo.scale-200'                       = 100
        }
        foreach ($key in $logos.Keys) {
            $size = $logos[$key]
            $png = [Drawing.Bitmap]::new($size, $size, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
            $graphics = [Drawing.Graphics]::FromImage($png)
            try {
                $graphics.CompositingQuality = [Drawing.Drawing2D.CompositingQuality]::HighQuality
                $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $graphics.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::HighQuality
                $graphics.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
                $graphics.Clear([Drawing.Color]::Transparent)
                $graphics.DrawImage($brand, 0, 0, $size, $size)
                $png.Save("$work\$key.png", [Drawing.Imaging.ImageFormat]::Png)
            }
            finally { $graphics.Dispose(); $png.Dispose() }
            $files.Add("Assets\$key.png", "$work\$key.png")
        }
    } finally { $brand.Dispose(); $icon.Dispose() }

    $map = @('[Files]') + @($files.Keys | Sort-Object | ForEach-Object { '"{0}" "{1}"' -f $files[$_], $_ })
    $map | Set-Content -LiteralPath "$work\mapping.txt" -Encoding Unicode
    $msix = "$work\$name.msix"
    $cer = "$work\$name.cer"
    $log = & "$SdkBin\makeappx.exe" pack /h SHA256 /f "$work\mapping.txt" /p $msix 2>&1
    if ($LASTEXITCODE) { throw ($log -join [Environment]::NewLine) }

    # Sign directly in the current user's CNG key store. No PFX or password file.
    $label = 'Jerry Workstation - local MSIX code signing'
    $cert = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert |
        Where-Object { $_.Subject -ceq $identity.Publisher -and $_.FriendlyName -ceq $label -and
            $_.HasPrivateKey -and $_.NotAfter -gt (Get-Date) } |
        Sort-Object NotAfter -Descending | Select-Object -First 1
    if (-not $cert) {
        $params = @{
            Subject = $identity.Publisher
            FriendlyName = $label
            CertStoreLocation = 'Cert:\CurrentUser\My'
            Type = 'Custom'
            KeyUsage = 'DigitalSignature'
            KeyAlgorithm = 'RSA'
            KeyLength = 3072
            KeyExportPolicy = 'NonExportable'
            Provider = 'Microsoft Software Key Storage Provider'
            HashAlgorithm = 'SHA256'
            TextExtension = '2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}'
            NotAfter = (Get-Date).AddYears(1)
        }
        $cert = New-SelfSignedCertificate @params
    }
    $rsa = [Security.Cryptography.X509Certificates.RSACertificateExtensions]::GetRSAPrivateKey($cert)
    try {
        if ($rsa.Key.ExportPolicy -ne [Security.Cryptography.CngExportPolicies]::None) {
            throw 'A non-exportable signing key is required.'
        }
    } finally { $rsa.Dispose() }
    [IO.File]::WriteAllBytes($cer, $cert.RawData)
    & "$SdkBin\signtool.exe" sign /fd SHA256 /s My /sha1 $cert.Thumbprint $msix | Out-Host
    if ($LASTEXITCODE) { throw 'SignTool failed.' }
    $report = & "$PSScriptRoot\Test-Msix.ps1" -Package $msix -Certificate $cer
    $report | ConvertTo-Json | Set-Content -LiteralPath "$work\$name.verification.json" -Encoding utf8
    foreach ($extension in 'msix','cer','verification.json') {
        Copy-Item -LiteralPath "$work\$name.$extension" -Destination $dest -Force
    }
    $installerHelper = Join-Path $PSScriptRoot 'Install-Msix.ps1'
    if (Test-Path -LiteralPath $installerHelper) {
        Copy-Item -LiteralPath $installerHelper -Destination $dest -Force
    }
    $report
}
finally {
    $actual = (Resolve-Path -LiteralPath $work).Path
    if ([IO.Path]::GetDirectoryName($actual) -eq $dest -and [IO.Path]::GetFileName($actual) -match '^\.msix-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $actual -Recurse -Force
    }
}
