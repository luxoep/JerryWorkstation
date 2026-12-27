#requires -Version 7.2
# Windows interactive regression fixture. Debug only, with an isolated, disposable data root.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
& dotnet build (Join-Path $root 'src/JerryWorkstation.App') -c Debug --nologo -v:quiet
if ($LASTEXITCODE) { throw 'Debug build failed.' }
$exe = (Resolve-Path -LiteralPath (Join-Path $root 'src/JerryWorkstation.App/bin/Debug/net8.0-windows10.0.19041.0/win-x64/JerryWorkstation.exe')).Path
$folder = [IO.Directory]::CreateDirectory((Join-Path $root ("artifacts/ui/" + [guid]::NewGuid().ToString('N')))).FullName
$old = $env:JERRY_WORKSTATION_HOME
try {
    $env:JERRY_WORKSTATION_HOME = $folder
    [IO.File]::WriteAllText((Join-Path $folder 'regression.sandbox'), 'Debug only')
    # The window must be visible to exercise WinUI composition.
    $app = Start-Process -FilePath $exe -ArgumentList '--ui-regression' -PassThru
    $deadline = [DateTime]::UtcNow.AddSeconds(20)
    $signal = Join-Path $folder 'window.ready'
    while (!(Test-Path -LiteralPath $signal)) {
        if ($app.HasExited -or [DateTime]::UtcNow -gt $deadline) { throw "No ready signal. Inspect $folder" }
        Start-Sleep -Milliseconds 100
    }
    $second = Start-Process -FilePath $exe -PassThru
    if (!$second.WaitForExit(6000) -or $second.ExitCode -ne 0 -or $app.HasExited) { throw 'Second launch was not redirected.' }
    'PASS  Second launch exits and the primary window remains active'
    if (!$app.WaitForExit(45000)) { throw "UI regression timeout. Inspect $folder" }
    $report = Get-Content -LiteralPath (Join-Path $folder 'window-check.txt') -Encoding UTF8
    $report
    if ($app.ExitCode -ne 0 -or $report -match '^FAIL' -or $report[-1] -notmatch 'never mutated') {
        throw "Window checks failed. Inspect $folder"
    }
    "UI report saved to $folder"
} finally { $env:JERRY_WORKSTATION_HOME = $old }
