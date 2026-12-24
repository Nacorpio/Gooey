<#
.SYNOPSIS
Runs the layout micro-benchmarks and judges them against their baselines (ADR-0012).

.DESCRIPTION
Runs the published benchmarks app (benchmarks/Gooey.Benchmarks) in rounds, each as a new process. Every benchmark lays
out a dense tree again, so its mean time is the cost of one frame that does that, and the bytes it allocates are the
bytes of that frame. The first round only warms the file cache and is not counted.

Allocation gates are exact: every benchmark must allocate the number of bytes stored in eng/performance-baselines.json
(zero for steady layout and for restyling). A benchmark that allocates by nature has a limit in allocatedBytesLimits instead.

The median over the counted rounds of a benchmark's mean time must not exceed the runner's baseline by more than the
tolerance stored with it. A runner type with no baseline for a benchmark is only warned about its timing, so that its
first runs can calibrate one; the report ends with the lines to store.

With -BaseExecutable the script also measures the benchmarks of the base commit on the same machine, alternating the
two, and fails when a benchmark is slower than at the base by more than pairedTolerance. This is the judgment that holds
where machines of one runner type differ by more than the tolerance.

Runs in Windows PowerShell 5.1 and in PowerShell 7.

.PARAMETER Executable
The built benchmarks app, Gooey.Benchmarks.dll, which runs with dotnet.

.PARAMETER Runner
The runner type whose baseline applies, a key under layout.baselines, for example 'reference'.

.PARAMETER Rounds
The number of counted rounds. The default is 3.

.PARAMETER BaseExecutable
The built benchmarks app of the base commit. Omit it to judge against the runner's baseline only.

.EXAMPLE
./eng/Measure-Layout.ps1 -Executable artifacts/benchmarks/Gooey.Benchmarks.dll -Runner reference
#>
param(
    [Parameter(Mandatory)] [string] $Executable,
    [Parameter(Mandatory)] [string] $Runner,
    [ValidateRange(1, 21)] [int] $Rounds = 3,
    [string] $BaseExecutable
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Statistics.ps1')

$baselines = Get-Content -Raw (Join-Path $PSScriptRoot 'performance-baselines.json') | ConvertFrom-Json
$layout = $baselines.layout
$work = Join-Path ([IO.Path]::GetTempPath()) ("gooey-layout-" + [Guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $work

# Returns what a run measured: a table from the name of each benchmark to its mean time in microseconds and its bytes per operation.
function Invoke-Benchmarks([string] $Path) {
    $artifacts = Join-Path $work ([Guid]::NewGuid().ToString('N'))
    # Windows PowerShell 5.1 turns each line the app writes to stderr into an error; keep them as output instead.
    $ErrorActionPreference = 'Continue'
    $output = & dotnet $Path --filter '*' --artifacts $artifacts 2>&1 | Out-String
    if ($LASTEXITCODE -ne 0) {
        Write-Host $output
        throw "The benchmarks app exited with code $LASTEXITCODE."
    }

    $ErrorActionPreference = 'Stop'
    $table = @{}
    foreach ($file in Get-ChildItem (Join-Path $artifacts 'results') -Filter '*-report-full.json') {
        $report = Get-Content -Raw $file.FullName | ConvertFrom-Json
        foreach ($benchmark in $report.Benchmarks) {
            $name = '{0}.{1}' -f ($benchmark.Type -split '\.')[-1], $benchmark.Method
            $table[$name] = [pscustomobject]@{ Microseconds = $benchmark.Statistics.Mean / 1000; Bytes = [long]$benchmark.Memory.BytesAllocatedPerOperation }
        }
    }

    if ($table.Count -eq 0) {
        Write-Host $output
        throw 'The benchmarks app wrote no results.'
    }

    $table
}

try {
    $null = Invoke-Benchmarks $Executable

    $new = @()
    $base = @()
    for ($i = 1; $i -le $Rounds; $i++) {
        # The order alternates, so neither app always runs on the caches the other one left.
        if ($BaseExecutable -and $i % 2 -eq 1) {
            $base += , (Invoke-Benchmarks $BaseExecutable)
        }

        $new += , (Invoke-Benchmarks $Executable)

        if ($BaseExecutable -and $i % 2 -eq 0) {
            $base += , (Invoke-Benchmarks $BaseExecutable)
        }
    }
}
finally {
    Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
}

$baseline = $layout.baselines.$Runner
$tolerance = if ($baseline -and $null -ne $baseline.tolerance) { $baseline.tolerance } else { $layout.tolerance }
$names = @($new[0].Keys | Sort-Object)
$failures = @()
$missing = @()
$rows = @()
foreach ($name in $names) {
    $times = [double[]] @($new | ForEach-Object { $_[$name].Microseconds })
    $bytes = @($new | ForEach-Object { $_[$name].Bytes } | Sort-Object -Unique)
    $median = Get-Median $times
    $row = "  {0}: median {1:F1} us (runs {2}), allocated {3} B" -f $name, $median, (Format-Runs $times), ($bytes -join ', ')

    # A benchmark that allocates by nature, such as building a Theme, has a limit of its own, which no round may pass. Its bytes vary by a few between rounds.
    $limitBytes = $layout.allocatedBytesLimits.$name
    if ($null -ne $limitBytes) {
        if (($bytes | Measure-Object -Maximum).Maximum -gt $limitBytes) {
            $failures += "$name allocated $($bytes -join ', ') bytes per operation, and the limit is $limitBytes."
        }
    }
    elseif ($bytes.Count -ne 1 -or $bytes[0] -ne $layout.allocatedBytes) {
        $failures += "$name allocated $($bytes -join ', ') bytes per frame, and the gate is $($layout.allocatedBytes)."
    }

    $baseMedian = $null
    if ($BaseExecutable) {
        # A benchmark that the base commit does not have has nothing to be compared with.
        $baseRows = @($base | ForEach-Object { $_[$name] })
        if ($baseRows.Count -eq $times.Count -and $baseRows -notcontains $null) {
            $baseTimes = [double[]] @($baseRows | ForEach-Object { $_.Microseconds })
            $slowdown = Get-Slowdown $baseTimes $times
            $baseMedian = Get-Median $baseTimes
            $row += ", base median {0:F1} us, slowdown {1:P1}" -f $baseMedian, $slowdown
            if ($slowdown -gt $layout.pairedTolerance) {
                $failures += ("{0} is {1:P1} slower than at the base commit on the same machine, past the limit of {2:P0}." -f $name, $slowdown, $layout.pairedTolerance)
            }
        }
    }

    $expected = if ($baseline) { $baseline.microseconds.$name } else { $null }
    if ($null -ne $expected) {
        $limit = $expected * (1 + $tolerance)
        $row += ", baseline {0:F1} us, limit {1:F1} us" -f $expected, $limit
        if ($median -gt $limit -and $null -ne $baseMedian -and $baseMedian -gt $limit) {
            # The base commit, measured on the same machine in the same job, is past the limit too, so this machine is slow and the change is not the cause. The paired comparison above decides.
            $row += " (past the limit, but so is the base commit on this machine)"
        }
        elseif ($median -gt $limit) {
            $failures += ("{0} took {1:F1} us, past the limit of {2:F1} us for runner '{3}'." -f $name, $median, $limit, $Runner)
        }
    }
    else {
        $missing += $name
        $row += ' (no baseline)'
    }

    $rows += $row
}

$report = @("Layout benchmarks on runner '$Runner', $Rounds rounds, tolerance $($tolerance.ToString('P0')):") + $rows
# A GitHub runner label moves to newer images over time, so the report names the image each measurement ran on.
if ($env:ImageOS) {
    $report += ("  runner image: {0} {1}" -f $env:ImageOS, $env:ImageVersion)
}

if ($missing.Count -gt 0) {
    $report += '  medians to store as the baseline (microseconds):'
    foreach ($name in $names) {
        $values = [double[]] @($new | ForEach-Object { $_[$name].Microseconds })
        $report += ('    "{0}": {1}' -f $name, (Get-Median $values).ToString('F1', [Globalization.CultureInfo]::InvariantCulture))
    }
}

$report | Write-Output

if ($env:GITHUB_STEP_SUMMARY) {
    @('### Layout micro-benchmarks', '', '```') + $report + @('```') | Add-Content -Path $env:GITHUB_STEP_SUMMARY -Encoding utf8
}

if ($failures.Count -gt 0) {
    throw ($failures -join [Environment]::NewLine)
}

if ($missing.Count -gt 0) {
    $message = "eng/performance-baselines.json has no baseline for runner '$Runner' for: $($missing -join ', '), so their timing is not judged yet."
    if ($env:GITHUB_ACTIONS) { Write-Output "::warning::$message" } else { Write-Warning $message }
    return
}

Write-Output "The layout benchmarks are within the baseline for runner '$Runner'."
