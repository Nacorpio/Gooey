<#
.SYNOPSIS
Measures the cold start of the NativeAOT smoke app and judges it against the baseline of a runner type.

.DESCRIPTION
Runs the published smoke app several times, each as a new process, and reads the line on which it reports the time
from process start to its first presented frame. The first run only warms the file cache and is not counted. The median
of the counted runs must not exceed the runner's baseline in eng/performance-baselines.json by more than the tolerance
stored there (ADR-0012), which a runner's baseline may override. The script also reports the median against the 150 ms
budget, which only the reference machine is held to, so a miss there is a warning.

Runs in Windows PowerShell 5.1 and in PowerShell 7.

.PARAMETER Executable
The published smoke app, Gooey.Smoke.exe.

.PARAMETER Runner
The runner type whose baseline applies, a key under coldStartToFirstFrame.baselines, for example 'reference'.

.PARAMETER Runs
The number of counted runs. The default is 11.

.EXAMPLE
./eng/Measure-ColdStart.ps1 -Executable artifacts/smoke/Gooey.Smoke.exe -Runner reference
#>
param(
    [Parameter(Mandatory)] [string] $Executable,
    [Parameter(Mandatory)] [string] $Runner,
    [ValidateRange(1, 101)] [int] $Runs = 11
)

$ErrorActionPreference = 'Stop'

$prefix = 'Cold start to first frame (ms): '
$baselines = Get-Content -Raw (Join-Path $PSScriptRoot 'performance-baselines.json') | ConvertFrom-Json
$scenario = $baselines.coldStartToFirstFrame

function Measure-ColdStartRun {
    # Windows PowerShell 5.1 turns each line the app writes to stderr into an error; keep them as output instead.
    $ErrorActionPreference = 'Continue'
    $output = & $Executable 2>&1 | Out-String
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

$warmUp = Measure-ColdStartRun
Write-Output ("Warm-up run, not counted: {0:F1} ms" -f $warmUp)

$samples = @(for ($i = 1; $i -le $Runs; $i++) { Measure-ColdStartRun })
$sorted = @($samples | Sort-Object)
$middle = [int][Math]::Floor($sorted.Count / 2)
if ($sorted.Count % 2 -eq 1) {
    $median = $sorted[$middle]
}
else {
    $median = ($sorted[$middle - 1] + $sorted[$middle]) / 2
}

$report = @(
    "Cold start to first frame on runner '$Runner', $Runs runs:",
    ("  median {0:F1} ms, fastest {1:F1} ms, slowest {2:F1} ms" -f $median, $sorted[0], $sorted[-1]),
    ("  runs: {0}" -f (($samples | ForEach-Object { $_.ToString('F1', [Globalization.CultureInfo]::InvariantCulture) }) -join ', '))
)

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

if ($median -gt $limit) {
    throw ("The median cold start of {0:F1} ms regressed past the limit of {1:F1} ms for runner '{2}'." -f $median, $limit, $Runner)
}

Write-Output "The cold start is within the baseline for runner '$Runner'."
