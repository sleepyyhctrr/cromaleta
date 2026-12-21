#requires -Version 7.0
# Generates the Cromaleta release-signing key pair. The private key stays OUTSIDE this
# repository (the script refuses to write inside it); the public key is printed to paste
# into ReleaseSigning.PublicKeyPem in src/Studio.Updates/ReleaseSigning.cs. Run once.
param([Parameter(Mandatory)][string]$KeyDir)
$ErrorActionPreference = 'Stop'
$keyDir = (Resolve-Path $KeyDir).Path
$repo = (Resolve-Path "$PSScriptRoot/..").Path
if ($keyDir -eq $repo -or $keyDir.StartsWith($repo + [IO.Path]::DirectorySeparatorChar)) {
    throw 'The private signing key must be stored outside the repository.'
}
$key = [System.Security.Cryptography.ECDsa]::Create([System.Security.Cryptography.ECCurve]::NamedCurve.nistP256)
try {
    $pub = "-----BEGIN PUBLIC KEY-----`n" +
        [Convert]::ToBase64String($key.ExportSubjectPublicKeyInfo(), [Base64FormattingOptions]::InsertLineBreaks) +
        "`n-----END PUBLIC KEY-----`n"
    $priv = "-----BEGIN PRIVATE KEY-----`n" +
        [Convert]::ToBase64String($key.ExportPkcs8PrivateKey(), [Base64FormattingOptions]::InsertLineBreaks) +
        "`n-----END PRIVATE KEY-----`n"
    New-Item -ItemType Directory -Force $keyDir | Out-Null
    [IO.File]::WriteAllText((Join-Path $keyDir 'cromaleta-signing-key.pem'), $priv)
    Write-Output "Private key written to $(Join-Path $keyDir 'cromaleta-signing-key.pem'). Keep it secret; never commit it."
    Write-Output 'Paste this public key into ReleaseSigning.PublicKeyPem (src/Studio.Updates/ReleaseSigning.cs):'
    Write-Output $pub
    Write-Output 'Once the constant is committed, every release needs a signed SHA256SUMS.txt (scripts/Sign-Release.ps1).'
} finally { $key.Dispose() }
