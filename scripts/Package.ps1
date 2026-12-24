#requires -Version 7.0
param([string]$Compiler = "$PSScriptRoot\..\.tools\nsis\Bin\makensis.exe")
$ErrorActionPreference='Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
Push-Location (Resolve-Path "$PSScriptRoot\..")
try {
    $ver = ([xml](Get-Content 'Directory.Build.props' -Raw)).Project.PropertyGroup.Version.Trim()
    $out = Join-Path $PWD 'artifacts'
    $stage = Join-Path $out ("package-" + [guid]::NewGuid().ToString('N'))
    $payload = Join-Path $stage 'payload'
    New-Item $payload -ItemType Directory -Force | Out-Null
    foreach ($project in 'Studio.App','Studio.Cli') {
        # Regenerate the lock for the exact self-contained win-x64 graph (--force-evaluate
        # guarantees the rewrite), then publish in locked mode so packaging cannot drift
        # from the resolved dependencies. The final restore below returns the repository
        # locks to their committed plain form.
        dotnet restore "src/$project" -r win-x64 -p:SelfContained=true -p:PublishReadyToRun=true --force-evaluate
        if ($LASTEXITCODE) {throw "restore $project"}
        dotnet publish "src/$project" -c Release -r win-x64 --self-contained true "-p:RestoreLockedMode=true" "-p:PublishReadyToRun=true" "-p:SatelliteResourceLanguages=es" "-p:DebugType=none" "-p:DebugSymbols=false" -o $payload
        if ($LASTEXITCODE) {throw "publish $project"}
    }
    $compilerFile = (Resolve-Path $Compiler).Path
    $nsis = Split-Path (Split-Path $compilerFile)
    $cache = (dotnet nuget locals global-packages --list).Split(': ',2)[1]
    $runtime = (Get-Content "$payload/Cromaleta.runtimeconfig.json" -Raw | ConvertFrom-Json).runtimeOptions.includedFrameworks
    New-Item "$payload/licenses" -ItemType Directory | Out-Null
    foreach ($fx in $runtime) {
        $base = Join-Path $cache ($fx.name.ToLowerInvariant()+'.runtime.win-x64\'+$fx.version)
        foreach ($notice in Get-ChildItem $base -File | Where-Object Name -Match '^(license|third-party-notices)(\.txt)?$') {
            Copy-Item $notice.FullName "$payload/licenses/$($fx.name)-$($notice.Name)"
        }
    }
    Copy-Item licenses/* "$payload/licenses"
    if ((Get-ChildItem "$payload/licenses").Count -lt 3) { throw 'Missing runtime licenses' }
    Copy-Item "$nsis/COPYING" "$payload/licenses/NSIS.txt"
    # Released v1 updaters accept only these two subdirectories. App translations
    # are compiled into Cromaleta.dll, independently of WPF satellite resources.
    foreach ($dir in Get-ChildItem $payload -Directory) {
        if ($dir.Name -cnotin 'es','licenses') { throw "Incompatible update directory: $($dir.Name)" }
    }
    Copy-Item LICENSE,THIRD_PARTY.md "$payload"
    'cromaleta-win-x64-v1' | Set-Content -LiteralPath "$payload/Cromaleta.distribution" -Encoding ascii -NoNewline
    Copy-Item 'src/Studio.App/Brand.ico','scripts/Setup.nsi' $stage
    $remove = @(
        foreach ($file in Get-ChildItem $payload -Recurse -File) {
            'Delete "$INSTDIR\' + [IO.Path]::GetRelativePath($payload,$file.FullName) + '"'
        }
        foreach ($dir in Get-ChildItem $payload -Recurse -Directory | Sort-Object FullName -Descending) {
            'RMDir "$INSTDIR\' + [IO.Path]::GetRelativePath($payload,$dir.FullName) + '"'
        }
    )
    $remove | Set-Content "$stage/remove-files.nsh" -Encoding utf8BOM
    & $compilerFile /V2 "/DAPP_VERSION=$ver" "$stage/Setup.nsi"
    if ($LASTEXITCODE) { throw 'NSIS build failed' }
    $setup="Cromaleta-$ver-win-x64-Setup.exe"
    $archive="Cromaleta-$ver-win-x64-Portable.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory($payload,"$stage/$archive")
    # The previous manifest and its signature describe other files. Without them, an
    # interrupted copy cannot pass for a verified release.
    foreach ($stale in 'SHA256SUMS.txt','SHA256SUMS.txt.sig') {
        if (Test-Path -LiteralPath "$out/$stale") { Remove-Item -LiteralPath "$out/$stale" }
    }
    Copy-Item "$stage/$setup" "$out/$setup" -Force
    Copy-Item "$stage/$archive" "$out/$archive" -Force
    Get-FileHash "$out/$archive","$out/$setup" | ForEach-Object {
        "$($_.Hash.ToLowerInvariant())  $([IO.Path]::GetFileName($_.Path))"
    } | Set-Content "$out/SHA256SUMS.txt" -Encoding ascii
    & "$PSScriptRoot/Save-Checksums.ps1" -Folder $out -Version $ver -Name $archive,$setup
    dotnet restore --force-evaluate | Out-Null
    if ($LASTEXITCODE) {throw 'Restore solution lock files'}
    Get-Content "$out/SHA256SUMS.txt"
} finally { Pop-Location }
