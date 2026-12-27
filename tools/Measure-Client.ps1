<#
.SYNOPSIS
Measures one Windows process during a short interaction or idle window.
.EXAMPLE
.\tools\Measure-Client.ps1 -ProcessId (Get-Process JerryWorkstation).Id -OutputPath .\sample.json
.NOTES
CPU is normalized by the measuring shell's logical CPU count. GPU values are
per-process 3D engine counters only. Separate DWM work and other engine types
are outside this measurement. The busiest engine avoids overlapping time sums.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [ValidateRange(1, 2147483647)] [int] $ProcessId,
    [ValidateRange(1, 300)] [int] $Seconds = 6,
    [string] $OutputPath
)

$ErrorActionPreference = 'Stop'
$target = Get-Process -Id $ProcessId
$logicalCpus = [Environment]::ProcessorCount

function Get-Client3DSnapshot {
    $query = @{
        ClassName = 'Win32_PerfRawData_GPUPerformanceCounters_GPUEngine'
        Filter = "Name LIKE 'pid[_]${ProcessId}[_]%engtype[_]3D'"
        Property = 'Name', 'Timestamp_Sys100NS', 'UtilizationPercentage'
    }
    $engines = @{}
    foreach ($entry in (Get-CimInstance @query)) {
        if ($null -ne $entry.UtilizationPercentage -and $null -ne $entry.Timestamp_Sys100NS) {
            $engines[$entry.Name] = $entry
        }
    }
    return $engines
}

$gpuNote = $null
try { $startGpu = Get-Client3DSnapshot }
catch { $gpuNote = $_.Exception.Message }

$started = [DateTimeOffset]::UtcNow
$startCpu = $target.TotalProcessorTime
if ($null -eq $startCpu) { throw 'Process CPU time is inaccessible.' }
$timer = [Diagnostics.Stopwatch]::StartNew()
Start-Sleep -Seconds $Seconds
$target.Refresh()
$endCpu = $target.TotalProcessorTime
$timer.Stop()
if ($null -eq $endCpu -or $target.HasExited) { throw 'Process unavailable at the end of the sample.' }

$engines = @()
if (-not $gpuNote) {
    try {
        $endGpu = Get-Client3DSnapshot
        foreach ($key in $startGpu.Keys) {
            if (-not $endGpu.ContainsKey($key)) { continue }
            # UtilizationPercentage is a raw PERF_100NSEC_TIMER. Subtract
            # integer counters before converting 100 ns ticks to milliseconds.
            $busy = [long]$endGpu[$key].UtilizationPercentage - [long]$startGpu[$key].UtilizationPercentage
            $elapsed = [long]$endGpu[$key].Timestamp_Sys100NS - [long]$startGpu[$key].Timestamp_Sys100NS
            if ($elapsed -le 0 -or $busy -lt 0 -or $busy -gt $elapsed) { continue }
            $engines += [pscustomobject]@{
                Name = $key
                SampleMs = $elapsed / 10000
                BusyMs = $busy / 10000
                UtilizationPct = [math]::Round(100 * $busy / $elapsed, 5)
            }
        }
        if ($engines.Count -eq 0) { $gpuNote = 'No matching, valid GPU 3D counter pair for this PID.' }
    }
    catch { $gpuNote = $_.Exception.Message }
}

$busiest = $null
if ($engines.Count) { $busiest = $engines | Sort-Object UtilizationPct -Descending | Select-Object -First 1 }
$cpuMs = ($endCpu - $startCpu).TotalMilliseconds
$result = [pscustomobject]@{
    ProcessId = $ProcessId
    ProcessName = $target.ProcessName
    StartedUtc = $started.ToString('o')
    SampleMs = $timer.Elapsed.TotalMilliseconds
    LogicalProcessors = $logicalCpus
    CpuMs = $cpuMs
    CpuCapacityPct = [math]::Round(100 * $cpuMs / $timer.Elapsed.TotalMilliseconds / $logicalCpus, 5)
    Gpu3DEnginesMeasured = $engines.Count
    BusiestGpu3DEngine = $busiest
    GpuNote = $gpuNote
}
if ($OutputPath) {
    $result | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $OutputPath -Encoding UTF8
}
$result
