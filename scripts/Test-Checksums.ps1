#requires -Version 7.0
# Check the artifacts of this checkout before any executable is started. After copying packages
# to another folder, run it there too: -Folder <copy> -Local.
param(
    [string]$Folder = "$PSScriptRoot/../artifacts",
    # Check only SHA256SUMS-<version>.txt, the manifest that travels with local copies.
    [switch]$Local
)
$ErrorActionPreference = 'Stop'
$ver = ([xml](Get-Content "$PSScriptRoot/../Directory.Build.props" -Raw)).Project.PropertyGroup.Version.Trim()
$packages = @("Cromaleta-$ver-win-x64-Portable.zip", "Cromaleta-$ver-win-x64-Setup.exe")
# Linux packages are optional. Their records travel in the same signed manifest, which their updater reads.
$linux = @('AppImage', 'deb', 'rpm', 'tar.gz') | ForEach-Object { "Cromaleta-$ver-linux-x64.$_" }
$msix = "Cromaleta-$ver-win-x64.msix"
function Test-Manifest([string]$File, [string[]]$Required, [string[]]$Allowed) {
    $seen = @()
    foreach ($line in Get-Content -LiteralPath "$Folder/$File") {
        if ($line -notmatch '^([a-fA-F0-9]{64})  (.+)$') { throw "Malformed checksum record in $File" }
        $digest, $name = $Matches[1], $Matches[2]
        if ($name -cnotin $Allowed -or $name -cin $seen) { throw "Unexpected or repeated artifact in ${File}: $name" }
        if ((Get-FileHash -LiteralPath "$Folder/$name" -Algorithm SHA256).Hash -ne $digest) {
            throw "SHA-256 mismatch in ${File}: $name"
        }
        $seen += $name
    }
    $missing = @($Required | Where-Object { $_ -cnotin $seen })
    if ($missing.Count) { throw "Missing SHA-256 in $File for $missing" }
}
if (!$Local) { Test-Manifest 'SHA256SUMS.txt' $packages ($packages + $linux) }
$versioned = "SHA256SUMS-$ver.txt"
if ($Local -or (Test-Path -LiteralPath "$Folder/$versioned")) {
    # In a copy, an MSIX lying next to the packages needs its record as well.
    $required = @($packages) + @(if ($Local -and (Test-Path -LiteralPath "$Folder/$msix")) { $msix })
    Test-Manifest $versioned $required (@($packages) + $msix)
}
