<#
.SYNOPSIS
Runs the token stream Scenario and judges it against its Performance Budget (ADR-0012).

.DESCRIPTION
Runs the published Scenarios app several times, each as a new process, and reads what it reports: the 99th percentile
frame time and the bytes its frames allocated. The first run only warms the file cache and is not counted.

Allocation gates are exact: the app fails when a tick without a new token allocates, and every run's frames with a new
token must allocate the number of bytes stored in eng/performance-baselines.json.

The median of the 99th percentile frame times of the counted runs must not exceed the runner's baseline by more than the
tolerance stored with it. A runner type with no baseline yet is only warned about its timing, so that its first runs can
calibrate one. The reference machine is also held to the budget; elsewhere a miss of the budget is a warning.

With -BaseExecutable the script also measures the app of the base commit on the same machine, alternating the two, and
fails when the new app is slower by more than pairedTolerance.

Runs in Windows PowerShell 5.1 and in PowerShell 7.

.PARAMETER Executable
The published Scenarios app, Gooey.Scenarios.exe.

.PARAMETER Runner
The runner type whose baseline applies, a key under tokenStreaming.baselines, for example 'reference'. The reference
machine renders on its graphics adapter, and every other runner on WARP.

.PARAMETER Runs
The number of counted runs. The default is 11.

.PARAMETER BaseExecutable
The published Scenarios app of the base commit. Omit it to judge against the runner's baseline only.

.EXAMPLE
./eng/Measure-TokenStream.ps1 -Executable artifacts/scenarios/Gooey.Scenarios.exe -Runner reference
#>
param(
    [Parameter(Mandatory)] [string] $Executable,
    [Parameter(Mandatory)] [string] $Runner,
    [ValidateRange(1, 101)] [int] $Runs = 11,
    [string] $BaseExecutable
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Statistics.ps1')

$timePrefix = '99th percentile frame time (ms): '
$bytesPrefix = 'Bytes allocated by frames with a new token: '
$baselines = Get-Content -Raw (Join-Path $PSScriptRoot 'performance-baselines.json') | ConvertFrom-Json
$scenario = $baselines.tokenStreaming
$arguments = @(if ($Runner -eq 'reference') { '--hardware' })

function Read-Number([string] $Output, [string] $Prefix) {
    $line = ($Output -split "`r?`n") | Where-Object { $_.StartsWith($Prefix) } | Select-Object -First 1
    if (-not $line) {
        Write-Host $Output
        throw "The Scenarios app printed no line that starts with '$Prefix'."
    }

    [double]::Parse($line.Substring($Prefix.Length), [Globalization.CultureInfo]::InvariantCulture)
}

function Invoke-Scenario([string] $Path) {
    # Windows PowerShell 5.1 turns each line the app writes to stderr into an error; keep them as output instead.
    $ErrorActionPreference = 'Continue'
    $output = & $Path @arguments 2>&1 | Out-String
    if ($LASTEXITCODE -ne 0) {
        Write-Host $output
        throw "The Scenarios app exited with code $LASTEXITCODE."
    }

    [pscustomobject]@{ Time = (Read-Number $output $timePrefix); Bytes = [long](Read-Number $output $bytesPrefix) }
}

$null = Invoke-Scenario $Executable
if ($BaseExecutable) {
    $null = Invoke-Scenario $BaseExecutable
}

$results = @()
$baseSamples = @()
for ($i = 1; $i -le $Runs; $i++) {
    # The order alternates, so neither app always runs on the caches the other one left.
    if ($BaseExecutable -and $i % 2 -eq 1) {
        $baseSamples += (Invoke-Scenario $BaseExecutable).Time
    }

    $results += Invoke-Scenario $Executable

    if ($BaseExecutable -and $i % 2 -eq 0) {
        $baseSamples += (Invoke-Scenario $BaseExecutable).Time
    }
}

$samples = [double[]] @($results | ForEach-Object { $_.Time })
$bytes = @($results | ForEach-Object { $_.Bytes } | Sort-Object -Unique)
$median = Get-Median $samples
$sorted = @($samples | Sort-Object)

$report = @(
    "Token stream, 99th percentile frame time on runner '$Runner', $Runs runs:",
    ("  median {0:F3} ms, fastest {1:F3} ms, slowest {2:F3} ms" -f $median, $sorted[0], $sorted[-1]),
    ("  runs: {0}" -f (Format-Runs $samples)),
    ("  bytes allocated by frames with a new token: {0}, gate {1}" -f ($bytes -join ', '), $scenario.newTokenAllocatedBytes)
)

if ($BaseExecutable) {
    $slowdown = Get-Slowdown $baseSamples $samples
    $report += @(
        ("  base median {0:F3} ms" -f (Get-Median $baseSamples)),
        ("  base runs: {0}" -f (Format-Runs $baseSamples)),
        ("  slowdown against the base {0:P1}, limit {1:P0}" -f $slowdown, $scenario.pairedTolerance)
    )
}

# A GitHub runner label moves to newer images over time, so the report names the image each measurement ran on.
if ($env:ImageOS) {
    $report += ("  runner image: {0} {1}" -f $env:ImageOS, $env:ImageVersion)
}

$baseline = $scenario.baselines.$Runner
if ($baseline) {
    $tolerance = if ($null -ne $baseline.tolerance) { $baseline.tolerance } else { $scenario.tolerance }
    $limit = $baseline.milliseconds * (1 + $tolerance)
    $report += ("  baseline {0:F3} ms, limit {1:F3} ms with a tolerance of {2:P0}" -f $baseline.milliseconds, $limit, $tolerance)
}

$report | Write-Output

if ($env:GITHUB_STEP_SUMMARY) {
    @('### Token stream at 100 tokens per second', '', '```') + $report + @('```') | Add-Content -Path $env:GITHUB_STEP_SUMMARY -Encoding utf8
}

function Write-Notice([string] $Message) {
    if ($env:GITHUB_ACTIONS) {
        Write-Output "::warning::$Message"
    }
    else {
        Write-Warning $Message
    }
}

if ($bytes.Count -ne 1 -or $bytes[0] -ne $scenario.newTokenAllocatedBytes) {
    throw ("Frames with a new token allocated {0} bytes, and the gate is {1}." -f ($bytes -join ', '), $scenario.newTokenAllocatedBytes)
}

if ($median -gt $scenario.budgetMilliseconds) {
    $message = "The 99th percentile frame time of {0:F3} ms is over the budget of {1} ms." -f $median, $scenario.budgetMilliseconds
    if ($Runner -eq 'reference') {
        throw $message
    }

    Write-Notice $message
}

if ($BaseExecutable -and $slowdown -gt $scenario.pairedTolerance) {
    throw ("The 99th percentile frame time is {0:P1} slower than the base commit on the same machine, past the limit of {1:P0}." -f $slowdown, $scenario.pairedTolerance)
}

if (-not $baseline) {
    Write-Notice "eng/performance-baselines.json has no token stream baseline for runner '$Runner', so its timing is not judged yet."
    return
}

if ($median -gt $limit) {
    throw ("The 99th percentile frame time of {0:F3} ms regressed past the limit of {1:F3} ms for runner '{2}'." -f $median, $limit, $Runner)
}

Write-Output "The token stream is within the baseline for runner '$Runner'."
