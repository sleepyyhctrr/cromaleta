$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '..\.tools'
New-Item $root -ItemType Directory -Force | Out-Null
$archive = Join-Path $root 'nsis.exe'
# SHA-256 from Microsoft's winget-pkgs manifest for NSIS.NSIS 3.13
$expected = 'DB9A1038BBC0E53FEF24F423FD609979BD578E942F1BE1198DB186D1C42652A3'
Invoke-WebRequest -Uri 'https://downloads.sourceforge.net/project/nsis/NSIS%203/3.13/nsis-3.13-setup.exe' -OutFile $archive
if ((Get-FileHash $archive -Algorithm SHA256).Hash -ne $expected) { throw 'NSIS checksum mismatch' }
$path = Join-Path $root 'nsis'
& 7z x -y "-o$path" $archive
if ($LASTEXITCODE) { throw '7-Zip failed' }
