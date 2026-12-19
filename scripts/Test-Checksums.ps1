#requires -Version 7.0
# Check both artifacts for this checkout before any executable is started.
$ErrorActionPreference = 'Stop'
$out = Join-Path $PSScriptRoot '../artifacts'
$ver = ([xml](Get-Content "$PSScriptRoot/../Directory.Build.props" -Raw)).Project.PropertyGroup.Version.Trim()
$expected = @("Cromaleta-$ver-win-x64-Portable.zip", "Cromaleta-$ver-win-x64-Setup.exe")
foreach ($line in Get-Content -LiteralPath "$out/SHA256SUMS.txt") {
    if ($line -notmatch '^([a-fA-F0-9]{64})  (.+)$') { throw 'Malformed checksum record' }
    $digest, $name = $Matches[1], $Matches[2]
    if ($name -cnotin $expected) { throw "Unexpected or repeated artifact: $name" }
    if ((Get-FileHash -LiteralPath "$out/$name" -Algorithm SHA256).Hash -ne $digest) {
        throw "SHA-256 mismatch: $name"
    }
    $expected = @($expected | Where-Object { $_ -cne $name })
}
if ($expected.Count) { throw "Missing SHA-256 for $expected" }
