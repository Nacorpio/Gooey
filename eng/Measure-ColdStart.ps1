<#
.SYNOPSIS
Measures the cold start of the NativeAOT smoke app and judges it against the baseline of a runner type.

.DESCRIPTION
Runs the published smoke app several times, each as a new process, and reads the line on which it reports the time
from process start to its first presented frame. The first run only warms the file cache and is not counted. The median
of the counted runs must not exceed the runner's baseline in eng/performance-baselines.json by more than the tolerance
stored there (ADR-0012), which a runner's baseline may override. The script also reports the median against the 150 ms
budget, which only the reference machine is held to, so a miss there is a warning.

With -BaseExecutable the script also measures the app of the base commit on the same machine, alternating the two, and
fails when the new app is slower by more than pairedTolerance. This cancels the speed of the machine, so the tolerance
can be narrow. The runner's baseline then only catches many small slowdowns that add up.

Runs in Windows PowerShell 5.1 and in PowerShell 7.

.PARAMETER Executable
The published smoke app, Gooey.Smoke.exe.

.PARAMETER Runner
The runner type whose baseline applies, a key under coldStartToFirstFrame.baselines, for example 'reference'.

.PARAMETER Runs
The number of counted runs. The default is 11.

.PARAMETER BaseExecutable
The published smoke app of the base commit. Omit it to judge against the runner's baseline only.

.EXAMPLE
./eng/Measure-ColdStart.ps1 -Executable artifacts/smoke/Gooey.Smoke.exe -Runner reference

.EXAMPLE
./eng/Measure-ColdStart.ps1 -Executable artifacts/smoke/Gooey.Smoke.exe -BaseExecutable artifacts/base-smoke/Gooey.Smoke.exe -Runner github-windows-2025
#>
param(
    [Parameter(Mandatory)] [string] $Executable,
    [Parameter(Mandatory)] [string] $Runner,
    [ValidateRange(1, 101)] [int] $Runs = 11,
    [string] $BaseExecutable
)

$ErrorActionPreference = 'Stop'

$prefix = 'Cold start to first frame (ms): '
$baselines = Get-Content -Raw (Join-Path $PSScriptRoot 'performance-baselines.json') | ConvertFrom-Json
$scenario = $baselines.coldStartToFirstFrame

function Measure-ColdStartRun([string] $Path) {
    # Windows PowerShell 5.1 turns each line the app writes to stderr into an error; keep them as output instead.
    $ErrorActionPreference = 'Continue'
    $output = & $Path 2>&1 | Out-String
    if ($LASTEXITCODE -ne 0) {
        Write-Host $output
        throw "The smoke app exited with code $LASTEXITCODE."
    }

    $line = ($output -split "`r?`n") | Where-Object { $_.StartsWith($prefix) } | Select-Object -First 1
    if (-not $line) {
        Write-Host $output
        throw "The smoke app printed no line that starts with '$prefix'."
    }

    [double]::Parse($line.Substring($prefix.Length), [Globalization.CultureInfo]::InvariantCulture)
}

function Get-Median([double[]] $Values) {
    $sorted = @($Values | Sort-Object)
    $middle = [int][Math]::Floor($sorted.Count / 2)
    if ($sorted.Count % 2 -eq 1) {
        return $sorted[$middle]
    }

    ($sorted[$middle - 1] + $sorted[$middle]) / 2
}

function Format-Runs([double[]] $Values) {
    ($Values | ForEach-Object { $_.ToString('F1', [Globalization.CultureInfo]::InvariantCulture) }) -join ', '
}

# Returns how much slower the new app is than the base app, as a fraction: 0.08 is 8 % slower, -0.05 is 5 % faster.
# The runs of the same index ran next to each other in time.
function Get-Slowdown([double[]] $BaseRuns, [double[]] $NewRuns) {
    # Each pair is divided before the median is taken, so a machine that speeds up or slows down during the job cancels out.
    $ratios = @(for ($i = 0; $i -lt $NewRuns.Count; $i++) { $NewRuns[$i] / $BaseRuns[$i] })
    (Get-Median $ratios) - 1
}

$warmUp = Measure-ColdStartRun $Executable
Write-Output ("Warm-up run, not counted: {0:F1} ms" -f $warmUp)
if ($BaseExecutable) {
    $null = Measure-ColdStartRun $BaseExecutable
}

$samples = @()
$baseSamples = @()
for ($i = 1; $i -le $Runs; $i++) {
    if (-not $BaseExecutable) {
        $samples += Measure-ColdStartRun $Executable
    }
    elseif ($i % 2 -eq 1) {
        # The order alternates, so neither app always runs on the caches the other one left.
        $baseSamples += Measure-ColdStartRun $BaseExecutable
        $samples += Measure-ColdStartRun $Executable
    }
    else {
        $samples += Measure-ColdStartRun $Executable
        $baseSamples += Measure-ColdStartRun $BaseExecutable
    }
}

$sorted = @($samples | Sort-Object)
$median = Get-Median $samples

$report = @(
    "Cold start to first frame on runner '$Runner', $Runs runs:",
    ("  median {0:F1} ms, fastest {1:F1} ms, slowest {2:F1} ms" -f $median, $sorted[0], $sorted[-1]),
    ("  runs: {0}" -f (Format-Runs $samples))
)

if ($BaseExecutable) {
    $slowdown = Get-Slowdown $baseSamples $samples
    $report += @(
        ("  base median {0:F1} ms" -f (Get-Median $baseSamples)),
        ("  base runs: {0}" -f (Format-Runs $baseSamples)),
        ("  slowdown against the base {0:P1}, limit {1:P0}" -f $slowdown, $scenario.pairedTolerance)
    )
}

# A GitHub runner label moves to newer images over time, so the report names the image each measurement ran on.
if ($env:ImageOS) {
    $report += ("  runner image: {0} {1}" -f $env:ImageOS, $env:ImageVersion)
}

$baseline = $scenario.baselines.$Runner
if (-not $baseline) {
    $report | Write-Output
    throw "eng/performance-baselines.json has no cold-start baseline for runner '$Runner'. Record one from a run on that runner type."
}

# Shared CI runners differ between machines far more than one machine differs between runs, so a runner type may widen it.
$tolerance = if ($null -ne $baseline.tolerance) { $baseline.tolerance } else { $scenario.tolerance }
$limit = $baseline.milliseconds * (1 + $tolerance)
$report += ("  baseline {0:F1} ms, limit {1:F1} ms with a tolerance of {2:P0}" -f $baseline.milliseconds, $limit, $tolerance)
$report | Write-Output

if ($env:GITHUB_STEP_SUMMARY) {
    @('### Cold start to first frame', '', '```') + $report + @('```') | Add-Content -Path $env:GITHUB_STEP_SUMMARY -Encoding utf8
}

if ($median -gt $scenario.budgetMilliseconds) {
    $message = "The median cold start of {0:F1} ms is over the budget of {1} ms in ADR-0012, which the reference machine is held to." -f $median, $scenario.budgetMilliseconds
    if ($env:GITHUB_ACTIONS) {
        Write-Output "::warning::$message"
    }
    else {
        Write-Warning $message
    }
}

if ($BaseExecutable -and $slowdown -gt $scenario.pairedTolerance) {
    throw ("The cold start is {0:P1} slower than the base commit on the same machine, past the limit of {1:P0}." -f $slowdown, $scenario.pairedTolerance)
}

if ($median -gt $limit) {
    throw ("The median cold start of {0:F1} ms regressed past the limit of {1:F1} ms for runner '{2}'." -f $median, $limit, $Runner)
}

Write-Output "The cold start is within the baseline for runner '$Runner'."
