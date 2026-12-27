# Run interactively on an unlocked desktop. Leave the benchmark window visible.
[CmdletBinding()]
param([string] $Exe = (Join-Path $PSScriptRoot '..\artifacts\publish\win-x64\JerryWorkstation.exe'))
$ErrorActionPreference = 'Stop'
$client = (Resolve-Path -LiteralPath $Exe).Path
$folder = Join-Path $PSScriptRoot ('..\artifacts\samples\' + [Guid]::NewGuid().ToString('N'))
$report = [IO.Directory]::CreateDirectory($folder).FullName
# Warm up the GPU counter provider before the timed process starts.
try { Get-CimInstance -ClassName Win32_PerfRawData_GPUPerformanceCounters_GPUEngine -Property Name -ErrorAction Stop | Out-Null }
catch { Write-Verbose $_.Exception.Message }
$previous = $env:JERRY_WORKSTATION_HOME
try {
    $env:JERRY_WORKSTATION_HOME = $report
    $app = Start-Process -FilePath $client -ArgumentList '--benchmark' -PassThru
    $limit = [DateTime]::UtcNow.AddSeconds(15)
    while (-not $app.MainWindowHandle) {
        if ($app.HasExited -or [DateTime]::UtcNow -gt $limit) { throw 'No visible WinUI benchmark window.' }
        Start-Sleep -Milliseconds 100
        $app.Refresh()
    }
    $limit = [DateTime]::UtcNow.AddSeconds(45)
    while (!(Test-Path -LiteralPath (Join-Path $report 'benchmark.ready'))) {
        if ($app.HasExited -or [DateTime]::UtcNow -gt $limit) { throw 'Rendering probe did not start.' }
        Start-Sleep -Milliseconds 80
    }
    Start-Sleep -Milliseconds 650
    & (Join-Path $PSScriptRoot 'Measure-Client.ps1') -ProcessId $app.Id -OutputPath (Join-Path $report 'hardware.json') -Seconds 6
    if (-not $app.WaitForExit(20000) -or $app.ExitCode -ne 0) { throw 'Client benchmark failed.' }
    $result = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $report 'rendering.json') | ConvertFrom-Json
    if ($result.RenderingCallbacks -lt 2) { throw 'Insufficient rendering callbacks. Keep the window visible.' }
    if ($result.Motion -and ($result.AnimatedSwitches -ne 30 -or $result.CompletedExits -ne 30)) {
        throw 'Expected 30 complete animated tab changes. See rendering.json for interrupted transitions.'
    }
    if ($result.Glass -and !$result.LocalAcrylic) { throw 'Missing in-app acrylic on navigation.' }
    $result | Format-List
    Write-Host "Reports saved to $report"
}
finally { $env:JERRY_WORKSTATION_HOME = $previous }
