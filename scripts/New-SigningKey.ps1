#requires -Version 7.0
# Generates the Cromaleta release-signing key pair. The private key stays OUTSIDE this
# repository (the script refuses to write inside it); the public key is printed to paste
# into ReleaseSigning.PublicKeyPem in src/Studio.Updates/ReleaseSigning.cs. Run once.
param([Parameter(Mandatory)][string]$KeyDir)
$ErrorActionPreference = 'Stop'
$keyDir = (Resolve-Path $KeyDir).Path
$repo = (Resolve-Path "$PSScriptRoot/..").Path
if ($keyDir -eq $repo -or $keyDir.StartsWith($repo + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'The private signing key must be stored outside the repository.'
}
# Losing the private key of a published public key leaves every installed copy without updates.
$target = Join-Path $keyDir 'cromaleta-signing-key.pem'
if (Test-Path -LiteralPath $target) { throw "A signing key already exists and will not be replaced: $target" }
$key = [System.Security.Cryptography.ECDsa]::Create([System.Security.Cryptography.ECCurve+NamedCurves]::nistP256)
try {
    $pub = "-----BEGIN PUBLIC KEY-----`n" +
        [Convert]::ToBase64String($key.ExportSubjectPublicKeyInfo(), [Base64FormattingOptions]::InsertLineBreaks) +
        "`n-----END PUBLIC KEY-----`n"
    $priv = "-----BEGIN PRIVATE KEY-----`n" +
        [Convert]::ToBase64String($key.ExportPkcs8PrivateKey(), [Base64FormattingOptions]::InsertLineBreaks) +
        "`n-----END PRIVATE KEY-----`n"
    $file = [IO.FileStream]::new($target, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write)
    try { $file.Write([Text.Encoding]::ASCII.GetBytes($priv)) } finally { $file.Dispose() }
    Write-Output "Private key written to $target. Keep it secret; never commit it."
    Write-Output 'Paste this public key into ReleaseSigning.PublicKeyPem (src/Studio.Updates/ReleaseSigning.cs):'
    Write-Output $pub
    Write-Output 'Once the constant is committed, every release needs a signed SHA256SUMS.txt (scripts/Sign-Release.ps1).'
} finally { $key.Dispose() }
