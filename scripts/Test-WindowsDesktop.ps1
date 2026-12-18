#requires -Version 5.1
# Run in Windows PowerShell, without the .NET SDK, on the target desktop.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$PortableZip,
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-fA-F]{64}$')][string]$Sha256,
    [switch]$RequireWindows10
)
$ErrorActionPreference = 'Stop'
$os = Get-CimInstance Win32_OperatingSystem -Property BuildNumber,ProductType
$build = [int]$os.BuildNumber
if ($os.ProductType -ne 1 -or $build -lt 17763 -or ![Environment]::Is64BitOperatingSystem) {
    throw 'Windows desktop x64, build 17763 or later, required.'
}
if ($RequireWindows10 -and $build -ge 22000) { throw 'This run requires a real Windows 10 desktop.' }
$zip = (Resolve-Path -LiteralPath $PortableZip).ProviderPath
if ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $Sha256) { throw 'Portable ZIP checksum mismatch' }
$oldTemp = $env:TEMP
$oldTmp = $env:TMP
$parent = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$lab = Join-Path $parent ('Cromaleta-Windows-' + [guid]::NewGuid().ToString('N'))
$bin = Join-Path $lab 'app'
New-Item -ItemType Directory -Path $lab -ErrorAction Stop | Out-Null
try {
    $env:TEMP = $env:TMP = $lab
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::ExtractToDirectory($zip, $bin)
    New-Item -ItemType File -Path (Join-Path $bin 'portable.flag') | Out-Null
    $app = Join-Path $bin 'Cromaleta.exe'
    $cli = Join-Path $bin 'cromactl.exe'
    $version = & $cli --version
    if ($LASTEXITCODE -ne 0) { throw 'CLI failed to start' }
    "Host build $build | Cromaleta $version | x64"
    $process = Start-Process -FilePath $app -ArgumentList '--smoke-test' -PassThru -WindowStyle Hidden
    if (!$process.WaitForExit(60000)) { throw 'Window startup timed out' }
    if ($process.ExitCode -ne 0) { throw "Window failed to start ($($process.ExitCode))" }
    $shell = & $cli verify
    if ($LASTEXITCODE -ne 0 -or !($shell -match 'Shell changed: True\. Restored: True\. Remaining files: 0\.')) {
        throw 'Explorer did not confirm both the change and the restoration.'
    }
    $target = (New-Item -ItemType Directory -Path (Join-Path $lab 'Photos 01')).FullName
    $preview = & $cli apply camera $target
    if ($LASTEXITCODE -ne 0 -or !($preview -match 'Preview only') -or (Get-ChildItem -LiteralPath $target -Force)) {
        throw 'Unexpected changes in preview'
    }
    $applied = & $cli apply camera $target --yes
    if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath (Join-Path $target 'desktop.ini'))) { throw 'Apply failed' }
    $id = [guid](($applied | Select-Object -Last 1) -split '\s+')[0]
    $history = & $cli history
    if ($LASTEXITCODE -ne 0 -or !($history -match "$id Applied")) { throw 'Missing history entry' }
    & $cli undo $id --yes
    if ($LASTEXITCODE -ne 0 -or (Get-ChildItem -LiteralPath $target -Force)) { throw 'Incomplete undo' }
    'PASS | WPF startup, Explorer change and restore, CLI preview, apply, history and undo'
} finally {
    $env:TEMP = $oldTemp
    $env:TMP = $oldTmp
    $resolved = (Resolve-Path -LiteralPath $lab).ProviderPath
    if ($resolved -eq $lab -and [IO.Path]::GetDirectoryName($resolved) -eq $parent.TrimEnd('\') -and
        [IO.Path]::GetFileName($resolved) -match '^Cromaleta-Windows-[0-9a-f]{32}$' -and
        !((Get-Item -LiteralPath $resolved -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
