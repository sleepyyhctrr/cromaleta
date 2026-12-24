#requires -Version 7.0
$ErrorActionPreference='Stop'
& "$PSScriptRoot/Test-Checksums.ps1"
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
[IO.Compression.ZipFile]::ExtractToDirectory("$root/Cromaleta-$ver-win-x64-Portable.zip",$portable)
New-Item -ItemType File -Path "$portable/portable.flag" | Out-Null
Invoke-PackageExecutable "$portable/Cromaleta.exe" '--smoke-test'
Invoke-PackageExecutable "$portable/Cromaleta.exe" '--page-test'
"Every page and studio tool opened from the package"
Invoke-PackageExecutable "$portable/cromactl.exe" 'verify'
$target = (New-Item -ItemType Directory -Path "$base/Portable test").FullName
Invoke-PackageExecutable "$portable/cromactl.exe" ('apply camera "' + $target + '" --yes')
$records = @(Get-ChildItem -LiteralPath "$portable/data" -File -Filter '*.json' |
    Where-Object BaseName -Match '^[0-9a-f]{32}$')
if ($records.Count -ne 1 -or !(Test-Path -LiteralPath "$target/desktop.ini")) {
    throw 'Missing portable journal or folder icon'
}
$id = [guid]::ParseExact($records[0].BaseName, 'N')
Invoke-PackageExecutable "$portable/cromactl.exe" "undo $id --yes"
if (Get-ChildItem -LiteralPath $target -Force) { throw 'Portable undo left files behind' }
"Portable application, local journal and undo across processes verified"
Invoke-PackageExecutable "$root/Cromaleta-$ver-win-x64-Setup.exe" "/S /ISOLATED /D=$dir"
if (!(Test-Path -LiteralPath "$dir/Uninstall.exe")) { throw "Missing uninstaller" }
Invoke-PackageExecutable "$dir/Cromaleta.exe" '--smoke-test'
Invoke-PackageExecutable "$dir/Cromaleta.exe" '--page-test'
Invoke-PackageExecutable "$dir/cromactl.exe" 'verify'
'keep' | Set-Content -LiteralPath "$dir/user-file.txt"
# The installer replaces an earlier installation by itself and respects any other folder.
Invoke-PackageExecutable "$root/Cromaleta-$ver-win-x64-Setup.exe" "/S /ISOLATED /D=$dir"
Invoke-PackageExecutable "$dir/Cromaleta.exe" '--page-test'
if ((Get-Content -LiteralPath "$dir/user-file.txt") -ne 'keep') { throw 'Replacing the installation lost a file' }
$other = Join-Path $base 'other'
New-Item -ItemType File -Path "$other/theirs.txt" -Force | Out-Null
$refused = Start-Process -FilePath "$root/Cromaleta-$ver-win-x64-Setup.exe" -ArgumentList "/S /ISOLATED /D=$other" -WindowStyle Hidden -PassThru -Wait
if ($refused.ExitCode -ne 3 -or @(Get-ChildItem -LiteralPath $other).Count -ne 1) { throw 'The installer wrote in a folder that is not its own' }
"Installing over an earlier copy verified"
Invoke-PackageExecutable "$dir/Uninstall.exe" "/S _?=$dir"
$remaining=Get-ChildItem -LiteralPath $dir -Force | Where-Object Name -ne 'Uninstall.exe'
if ($remaining.Count -ne 1 -or $remaining.Name -ne 'user-file.txt' -or (Get-Content -LiteralPath "$dir/user-file.txt") -ne 'keep') { throw "Uninstall check failed" }
"Isolated install, application, CLI, uninstall and unrelated file preservation verified"
if ((Resolve-Path -LiteralPath $base).Path.StartsWith((Join-Path ([IO.Path]::GetTempPath()) 'Cromaleta-package-check-'),[StringComparison]::OrdinalIgnoreCase)) {
    Remove-Item -LiteralPath $base -Recurse -Force
}
