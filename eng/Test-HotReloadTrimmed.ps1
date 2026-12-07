<#
.SYNOPSIS
Checks that a NativeAOT publish contains no Hot Reload code.

.DESCRIPTION
Publishes the smoke app twice with the map of its native code: as a release build, and as a control with Hot Reload
forced on. The release build must contain none of the methods below, and the control must contain all of them, which
shows that the check would notice them. The release publish must also run to a clean exit.
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'samples/Gooey.Smoke/Gooey.Smoke.csproj'
$work = Join-Path ([System.IO.Path]::GetTempPath()) "gooey-hot-reload-$PID"

# The names the compiler gives the native code of the methods that only Hot Reload needs.
$methods = @(
    'Gooey_Gooey_HotReload__Register',
    'Gooey_Gooey_ReloadTracker__',
    'Gooey_Gooey_ReloadTracker__Track',
    'Gooey_Gooey_ReloadTracker__Remount',
    'Gooey_Gooey_MountRecord',
    'Gooey_Gooey_DeclaringTypeHotReloadStrategy__',
    'Gooey_Gooey_ElementStore__TryFillEmptied',
    'Gooey_Gooey_ElementStore__InTreeOrder',
    'Gooey_Gooey_Window__Empty',
    'Gooey_Gooey_ThemeFileWatcher__Reload',
    'Gooey_Gooey_ThemeFileWatcher__TryRead'
)

function Publish-Smoke([string]$name, [string[]]$properties) {
    $directory = Join-Path $work $name
    $map = Join-Path $directory 'map.xml'

    # Each publish has its own intermediate directory, so neither reuses what the other compiled.
    $output = & dotnet publish $project --configuration Release --runtime win-x64 --output (Join-Path $directory 'app') `
        --artifacts-path (Join-Path $directory 'artifacts') -p:IlcGenerateMapFile=true "-p:IlcMapFileName=$map" @properties
    if ($LASTEXITCODE -ne 0) { throw "Publishing the smoke app ($name) failed:`n$($output -join "`n")" }

    $found = Get-ChildItem -Path $directory -Recurse -Filter '*.map.xml' | Select-Object -First 1
    if (-not $found) { $found = Get-Item -Path $map }

    [pscustomobject]@{ Map = $found.FullName; Executable = Join-Path $directory 'app/Gooey.Smoke.exe' }
}

try {
    $release = Publish-Smoke 'release' @()
    $control = Publish-Smoke 'control' @('-p:MetadataUpdaterSupport=true')

    $failures = @()
    foreach ($method in $methods) {
        if (Select-String -Path $release.Map -SimpleMatch $method -Quiet) { $failures += "The release publish contains $method." }
        if (-not (Select-String -Path $control.Map -SimpleMatch $method -Quiet)) { $failures += "The control publish does not contain $method, so the check cannot see it." }
    }

    if ($failures) { throw ($failures -join "`n") }

    & $release.Executable
    if ($LASTEXITCODE -ne 0) { throw "The release publish of the smoke app exited with code $LASTEXITCODE." }

    "The NativeAOT release publish contains none of the $($methods.Count) Hot Reload methods that the control publish contains."
}
finally {
    Remove-Item -Path $work -Recurse -Force -Confirm:$false -ErrorAction SilentlyContinue
}
