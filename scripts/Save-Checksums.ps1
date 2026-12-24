#requires -Version 7.0
# Records the SHA-256 of the artifacts just written in SHA256SUMS-<version>.txt, the local
# manifest of one version (installer, portable ZIP and MSIX). Records of artifacts that were
# not rebuilt are kept as they are: hashing them again would bless a file replaced by hand.
param(
    [Parameter(Mandatory)][string]$Folder,
    [Parameter(Mandatory)][string]$Version,
    [Parameter(Mandatory)][string[]]$Name
)
$ErrorActionPreference = 'Stop'
$manifest = Join-Path $Folder "SHA256SUMS-$Version.txt"
$records = [Collections.Generic.SortedDictionary[string,string]]::new([StringComparer]::Ordinal)
if (Test-Path -LiteralPath $manifest) {
    foreach ($line in Get-Content -LiteralPath $manifest) {
        if ($line -notmatch '^([a-fA-F0-9]{64})  (.+)$') { throw "Malformed checksum record in $manifest" }
        if (Test-Path -LiteralPath (Join-Path $Folder $Matches[2])) { $records[$Matches[2]] = $Matches[1].ToLowerInvariant() }
    }
}
foreach ($file in $Name) {
    $records[$file] = (Get-FileHash -LiteralPath (Join-Path $Folder $file) -Algorithm SHA256).Hash.ToLowerInvariant()
}
$temporary = "$manifest.$([guid]::NewGuid().ToString('N')).tmp"
$records.GetEnumerator() | ForEach-Object { "$($_.Value)  $($_.Key)" } | Set-Content -LiteralPath $temporary -Encoding ascii
Move-Item -LiteralPath $temporary -Destination $manifest -Force
