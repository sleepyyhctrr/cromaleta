$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '..\.tools'
New-Item $root -ItemType Directory -Force | Out-Null
$archive = Join-Path $root 'nsis.exe'
# SHA-256 from Microsoft's winget-pkgs manifest for NSIS.NSIS 3.13
$expected = 'DB9A1038BBC0E53FEF24F423FD609979BD578E942F1BE1198DB186D1C42652A3'
$uri = 'https://downloads.sourceforge.net/project/nsis/NSIS%203/3.13/nsis-3.13-setup.exe?viasf=1'
$curl = Get-Command curl.exe -ErrorAction SilentlyContinue
if ($curl) {
    # SourceForge may serve an HTML challenge to browser-like clients. The
    # direct mirror endpoint with curl's own user agent returns the installer.
    & $curl.Source -fsSL --retry 3 --retry-delay 2 -A 'curl/8.0' -o $archive $uri
    if ($LASTEXITCODE) { throw 'NSIS download failed' }
} else {
    $agent = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64)'
    $page = Invoke-WebRequest -Uri $uri -UserAgent $agent -SessionVariable sf
    $content = $page.Content
    if ($content -isnot [byte[]]) {
        $match = [regex]::Match([string]$content, 'content="\d+;\s*url=([^"]+)"')
        if (-not $match.Success) { throw 'NSIS download page did not return a binary or redirect' }
        $next = [System.Net.WebUtility]::HtmlDecode($match.Groups[1].Value)
        $response = Invoke-WebRequest -Uri $next -UserAgent $agent -WebSession $sf -Headers @{ Referer = $uri }
        $content = $response.Content
    }
    if ($content -isnot [byte[]]) { throw 'NSIS download did not return a binary' }
    [IO.File]::WriteAllBytes($archive, $content)
}
if ((Get-FileHash $archive -Algorithm SHA256).Hash -ne $expected) { throw 'NSIS checksum mismatch' }
$path = Join-Path $root 'nsis'
& 7z x -y "-o$path" $archive
if ($LASTEXITCODE) { throw '7-Zip failed' }
