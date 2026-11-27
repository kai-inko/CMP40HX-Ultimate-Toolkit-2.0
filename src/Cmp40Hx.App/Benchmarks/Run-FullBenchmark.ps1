<#
.SYNOPSIS
Runs the clpeak CUDA compute and bandwidth categories used by Cyridd/cmpunlocker.
.DESCRIPTION
Run from a normal PowerShell session. Uses the toolkit's local clpeak by default.
To use another trusted Windows CUDA release, pass -ClpeakPath.
For cuBLASLt rows, follow clpeak's CUDA Toolkit/library setup. No downloads,
driver changes or elevation are performed by this script.
.PARAMETER BandwidthOnly
Run only the bandwidth category: global, local/shared, image/texture memory,
and host/device transfers, as supported by the selected clpeak CUDA build.
#>
[CmdletBinding()]
param(
    [string]$ClpeakPath = (Join-Path $PSScriptRoot 'clpeak\clpeak.exe'),

    [string]$OutputFile,

    [switch]$BandwidthOnly
)

$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $ClpeakPath -PathType Leaf)) {
    throw "clpeak.exe not found at '$ClpeakPath'. Use the toolkit's clpeak install button or pass -ClpeakPath."
}
$tool = Get-Item -LiteralPath $ClpeakPath
if ($tool -isnot [System.IO.FileInfo] -or $tool.Name -ine 'clpeak.exe') {
    throw 'Specify the path to a trusted clpeak.exe from the Windows CUDA release.'
}

$inventory = @(& $tool.FullName --cuda --list-devices)
if ($LASTEXITCODE -ne 0) {
    throw "clpeak device discovery failed (exit $LASTEXITCODE)."
}
$devices = @(foreach ($line in $inventory) {
    if ($line -match '^\s*(cuda:[0-9]+)\s+.*\bCMP\s*40HX\b') {
        $Matches[1]
    }
})
if ($devices.Count -eq 0) {
    $inventory | Write-Host
    throw 'clpeak did not list a CMP 40HX on the CUDA backend. No benchmark ran.'
}

$deviceList = $devices -join ','
$runArgs = @('--cuda', '--devices', $deviceList, '--bandwidth')
$suite = 'bandwidth only'
if (-not $BandwidthOnly) {
    $runArgs += '--compute'
    $suite = 'compute + bandwidth'
}
if ($OutputFile) {
    $runArgs += @('-o', $OutputFile)
}

Write-Host "clpeak CUDA ${suite}: $deviceList"
& $tool.FullName @runArgs
if ($LASTEXITCODE -ne 0) {
    throw "clpeak benchmark failed (exit $LASTEXITCODE)."
}
