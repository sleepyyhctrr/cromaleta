#requires -Version 7.0
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot/Test-Checksums.ps1"
Push-Location (Resolve-Path "$PSScriptRoot/..")
try {
    $base = [version]([xml](Get-Content 'Directory.Build.props' -Raw)).Project.PropertyGroup.Version
    $next = "$($base.Major).$($base.Minor).$($base.Build + 1)"
    $lab = [IO.Directory]::CreateTempSubdirectory("Cromaleta-update-lab-").FullName
    $dir = Join-Path $lab 'installed'
    $candidate = Join-Path $lab 'next'
    $archive = Join-Path $lab 'next.zip'
    'Isolated update test only' | Set-Content (Join-Path $lab 'lab.marker')
    function Invoke-IsolatedSetup([string]$File, [string]$Parameters) {
        $p = Start-Process -FilePath $File -ArgumentList $Parameters -PassThru -WindowStyle Hidden
        if (!$p.WaitForExit(60000) -or $p.ExitCode -ne 0) {throw 'Isolated setup failed'}
    }
    Invoke-IsolatedSetup "$PWD/artifacts/Cromaleta-$base-win-x64-Setup.exe" "/S /ISOLATED /D=$dir"
    foreach ($project in 'Studio.App','Studio.Cli') {
        # Locked publish of the candidate: resolve the exact graph (including the bumped
        # version) first, then publish with restore locked against it.
        dotnet restore "src/$project" -r win-x64 -p:SelfContained=true "-p:Version=$next"
        if ($LASTEXITCODE) {throw "restore $project"}
        dotnet publish "src/$project" -c Release -r win-x64 --self-contained true "-p:Version=$next" "-p:RestoreLockedMode=true" "-p:SatelliteResourceLanguages=es" --artifacts-path "$lab/build" -o $candidate
        if ($LASTEXITCODE) {throw "publish $project"}
    }
    Copy-Item "$dir/Cromaleta.distribution","$dir/LICENSE","$dir/THIRD_PARTY.md" $candidate
    Copy-Item "$dir/licenses" $candidate -Recurse
    [IO.Compression.ZipFile]::CreateFromDirectory($candidate, $archive)
    dotnet run --project tools/Studio.QA -c Release --no-build -- --update-cycle $dir $archive "v$next"
    if ($LASTEXITCODE) {throw 'Update cycle failed'}
    Invoke-IsolatedSetup "$dir/Uninstall.exe" "/S _?=$dir"
    if (Test-Path -LiteralPath "$dir/.cromaleta-versions") { throw 'Installed versions remain' }
    if ((Get-Content -LiteralPath "$dir/data/example.txt") -ne 'keep') { throw 'Lost portable data' }
    'OK · isolated uninstall after update preserved user data'
    $checked = (Resolve-Path -LiteralPath $lab).Path
    if ($checked -eq $lab -and $checked.StartsWith((Join-Path ([IO.Path]::GetTempPath()) 'Cromaleta-update-lab-'),[StringComparison]::OrdinalIgnoreCase)) {
        Remove-Item -LiteralPath $checked -Recurse -Force
    }
} finally {
    dotnet restore --force-evaluate | Out-Null
    Pop-Location
}
