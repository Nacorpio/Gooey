# What the scripts that measure performance share. Dot-source this file.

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
