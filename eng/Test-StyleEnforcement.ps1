<#
.SYNOPSIS
Checks that the build fails on a violation of the code style in AGENTS.md.

.DESCRIPTION
Builds tests/StyleViolations, which breaks the style on purpose, and fails unless the build fails
with every rule the fixture breaks.
#>
$ErrorActionPreference = 'Stop'

$project = Join-Path $PSScriptRoot '..\tests\StyleViolations\StyleViolations.csproj'
$expected = @('IDE0161', 'IDE0040', 'IDE1006')

$output = & dotnet build $project --no-incremental 2>&1 | Out-String
$exitCode = $LASTEXITCODE

if ($exitCode -eq 0) {
    Write-Error "The style violations fixture built without errors, so the code style is not enforced."
}

$missing = $expected | Where-Object { $output -notmatch "error $_" }
if ($missing) {
    Write-Output $output
    Write-Error "The build did not fail with: $($missing -join ', ')."
}

Write-Output "The build fails on each style violation: $($expected -join ', ')."

# The failed build above left its exit code in $LASTEXITCODE, which GitHub Actions would report as this script's own.
exit 0
