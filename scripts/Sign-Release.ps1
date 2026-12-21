#requires -Version 7.0
# Signs a release SHA256SUMS.txt with the ECDSA P-256 private key made by New-SigningKey.ps1
# and writes SHA256SUMS.txt.sig (raw DER) next to it. Attach both files to the GitHub release.
# While ReleaseSigning.PublicKeyPem is empty the signature is optional; once it is filled in,
# every update download requires a matching signature.
param(
    [Parameter(Mandatory)][string]$KeyFile,
    [Parameter(Mandatory)][string]$SumsFile
)
$ErrorActionPreference = 'Stop'
$keyFile = (Resolve-Path $KeyFile).Path
$repo = (Resolve-Path "$PSScriptRoot/..").Path
if ($keyFile.StartsWith($repo + [IO.Path]::DirectorySeparatorChar)) {
    Write-Warning 'The private key lives inside the repository. Move it out before signing releases.'
}
$sums = (Resolve-Path $SumsFile).Path
$bytes = [IO.File]::ReadAllBytes($sums)
if ($bytes.Length -eq 0) { throw 'Empty SHA256SUMS.txt' }
$key = [System.Security.Cryptography.ECDsa]::Create()
try {
    $key.ImportFromPem([IO.File]::ReadAllText($keyFile))
    $signature = $key.SignData($bytes, [System.Security.Cryptography.HashAlgorithmName]::SHA256)
    $target = Join-Path (Split-Path $sums) 'SHA256SUMS.txt.sig'
    [IO.File]::WriteAllBytes($target, $signature)
    Write-Output "Signed $(Split-Path $sums -Leaf) -> $target ($($signature.Length) bytes, ECDSA P-256 SHA-256)."
    Write-Output 'Attach SHA256SUMS.txt and SHA256SUMS.txt.sig to the release.'
} finally { $key.Dispose() }
