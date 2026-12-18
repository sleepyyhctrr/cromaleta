#requires -Version 7.0
$ErrorActionPreference='Stop'
$root = (Resolve-Path "$PSScriptRoot/../artifacts").Path
$ver = ([xml](Get-Content "$PSScriptRoot/../Directory.Build.props" -Raw)).Project.PropertyGroup.Version.Trim()
$base = [IO.Directory]::CreateTempSubdirectory("Cromaleta-package-check-").FullName
$dir = Join-Path $base 'installed'
$portable = Join-Path $base 'portable'
function Invoke-PackageExecutable {
    param([string]$Path,[string]$Arguments)
    $proc = Start-Process -FilePath $Path -ArgumentList $Arguments -WindowStyle Hidden -PassThru
    if (!$proc.WaitForExit(45000)) {throw "Timeout for $Path"}
    if ($proc.ExitCode -ne 0) {throw "$Path exit $($proc.ExitCode)"}
}
foreach ($line in Get-Content "$root/SHA256SUMS.txt") {
    $expected,$name=$line -split '  ',2
    if ($name -notmatch '^Cromaleta-[0-9.]+-win-x64-(Portable.zip|Setup.exe)$') { throw 'Unexpected name' }
    if ((Get-FileHash -LiteralPath "$root/$name").Hash -ne $expected) { throw 'SHA-256 mismatch' }
}
[IO.Compression.ZipFile]::ExtractToDirectory("$root/Cromaleta-$ver-win-x64-Portable.zip",$portable)
Invoke-PackageExecutable "$portable/Cromaleta.exe" '--smoke-test'
Invoke-PackageExecutable "$portable/cromactl.exe" 'verify'
"Portable verified"
Invoke-PackageExecutable "$root/Cromaleta-$ver-win-x64-Setup.exe" "/S /ISOLATED /D=$dir"
if (!(Test-Path -LiteralPath "$dir/Uninstall.exe")) { throw "Missing uninstaller" }
Invoke-PackageExecutable "$dir/Cromaleta.exe" '--smoke-test'
Invoke-PackageExecutable "$dir/cromactl.exe" 'verify'
'keep' | Set-Content -LiteralPath "$dir/user-file.txt"
Invoke-PackageExecutable "$dir/Uninstall.exe" "/S _?=$dir"
$remaining=Get-ChildItem -LiteralPath $dir -Force | Where-Object Name -ne 'Uninstall.exe'
if ($remaining.Count -ne 1 -or $remaining.Name -ne 'user-file.txt' -or (Get-Content -LiteralPath "$dir/user-file.txt") -ne 'keep') { throw "Uninstall check failed" }
"Isolated install, application, CLI, uninstall and unrelated file preservation verified"
if ((Resolve-Path -LiteralPath $base).Path.StartsWith((Join-Path ([IO.Path]::GetTempPath()) 'Cromaleta-package-check-'),[StringComparison]::OrdinalIgnoreCase)) {
    Remove-Item -LiteralPath $base -Recurse -Force
}
