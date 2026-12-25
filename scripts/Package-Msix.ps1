#requires -Version 7.0
param(
    [string]$IdentityName = 'Nirela.Cromaleta',
    [string]$Publisher = 'CN=3FBA1171-022C-4DC1-9817-69E74947FF5B',
    [string]$PublisherDisplayName = 'Nirela',
    [string]$MakeAppx = '',
    [string]$MakePri = ''
)
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
Push-Location (Resolve-Path "$PSScriptRoot\..")
try {
    $ver = ([xml](Get-Content 'Directory.Build.props' -Raw)).Project.PropertyGroup.Version.Trim()
    $msixVer = "$ver.0"
    $out = Join-Path $PWD 'artifacts'
    $stage = Join-Path $out ("msix-" + [guid]::NewGuid().ToString('N'))
    $payload = Join-Path $stage 'payload'
    $assets = Join-Path $payload 'Assets'
    New-Item $assets -ItemType Directory -Force | Out-Null

    foreach ($project in 'Studio.App', 'Studio.Cli') {
        # Same locked pattern as Package.ps1: resolve the exact win-x64 self-contained
        # graph (forced lock rewrite), publish with restore locked, and let the trailing
        # restore return the plain locks.
        dotnet restore "src/$project" -r win-x64 -p:SelfContained=true -p:PublishReadyToRun=true --force-evaluate
        if ($LASTEXITCODE) { throw "restore $project" }
        dotnet publish "src/$project" -c Release -r win-x64 --self-contained true "-p:RestoreLockedMode=true" "-p:PublishReadyToRun=true" "-p:DebugType=none" "-p:DebugSymbols=false" -o $payload
        if ($LASTEXITCODE) { throw "publish $project" }
    }

    foreach ($language in 'es', 'zh-Hans') {
        if (!(Test-Path "$payload/$language/PresentationFramework.resources.dll")) { throw "Missing WPF resources for $language" }
    }
    Copy-Item LICENSE, THIRD_PARTY.md $payload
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


    # Generate official Microsoft Store visual assets from docs/images/logo.png
    Add-Type -AssemblyName System.Drawing
    $src = [System.Drawing.Image]::FromFile((Resolve-Path 'docs\images\logo.png').Path)
    try {
        function Save-Tile([string]$Path, [int]$W, [int]$H, [int]$Pad) {
            $bmp = New-Object System.Drawing.Bitmap($W, $H)
            $g = [System.Drawing.Graphics]::FromImage($bmp)
            $g.Clear([System.Drawing.Color]::Transparent)
            $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
            $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
            $side = [Math]::Min($W, $H) - ($Pad * 2)
            $x = [int](($W - $side) / 2)
            $y = [int](($H - $side) / 2)
            $g.DrawImage($src, $x, $y, $side, $side)
            $bmp.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
            $g.Dispose(); $bmp.Dispose()
        }
        Save-Tile (Join-Path $assets 'StoreLogo.png') 50 50 3
        Save-Tile (Join-Path $assets 'Square44x44Logo.png') 44 44 2
        # The taskbar, Start and Alt+Tab ask for an exact size, and draw a plate behind when there is no unplated one.
        foreach ($size in 16, 20, 24, 30, 32, 36, 40, 48, 60, 64, 72, 80, 96, 256) {
            foreach ($form in '', '_altform-unplated', '_altform-lightunplated') {
                Save-Tile (Join-Path $assets "Square44x44Logo.targetsize-$size$form.png") $size $size 0
            }
        }
        Save-Tile (Join-Path $assets 'Square150x150Logo.png') 150 150 16
        Save-Tile (Join-Path $assets 'Wide310x150Logo.png') 310 150 18
        Save-Tile (Join-Path $out 'MSStore-Logo-300x300.png') 300 300 24
    } finally {
        $src.Dispose()
    }

    $manifest = (Get-Content 'scripts\AppxManifest.xml' -Raw -Encoding utf8)
    $manifest = $manifest.Replace('__IDENTITY_NAME__', $IdentityName).Replace('__PUBLISHER__', $Publisher).Replace('__PUBLISHER_DISPLAY__', $PublisherDisplayName).Replace('__VERSION__', $msixVer)
    [IO.File]::WriteAllText((Join-Path $payload 'AppxManifest.xml'), $manifest, [Text.UTF8Encoding]::new($false))

    if (-not $MakeAppx) {
        $found = Get-ChildItem 'C:\Program Files (x86)\Windows Kits\10\bin' -Filter 'makeappx.exe' -Recurse -ErrorAction SilentlyContinue |
            Where-Object FullName -like '*\x64\*' | Sort-Object FullName -Descending | Select-Object -First 1
        if ($found) { $MakeAppx = $found.FullName }
    }
    if (-not $MakePri -and $MakeAppx) { $MakePri = Join-Path (Split-Path $MakeAppx) 'makepri.exe' }

    $msixOut = Join-Path $out "Cromaleta-$ver-win-x64.msix"
    if ($MakeAppx -and (Test-Path -LiteralPath $MakeAppx)) {
        # Windows only finds the sizes and forms of an icon through the resource index. Only the icons are indexed.
        if (!(Test-Path -LiteralPath $MakePri)) { throw 'makepri.exe not found next to makeappx.exe' }
        $index = Join-Path $stage 'index'
        New-Item $index -ItemType Directory | Out-Null
        Copy-Item $assets $index -Recurse
        $config = Join-Path $stage 'priconfig.xml'
        & $MakePri createconfig /cf $config /dq en-US /pv 10.0.0 /o | Out-Null
        if ($LASTEXITCODE) { throw 'makepri createconfig failed' }
        # One package holds everything: without this, some scales would go to files that are not packed.
        $rules = [xml](Get-Content $config -Raw)
        foreach ($node in @($rules.SelectNodes('//packaging'))) { [void]$node.ParentNode.RemoveChild($node) }
        $rules.Save($config)
        & $MakePri new /pr $index /cf $config /in $IdentityName /of (Join-Path $payload 'resources.pri') /o | Out-Null
        if ($LASTEXITCODE) { throw 'makepri new failed' }
        & $MakeAppx pack /d $payload /p $msixOut /o
        if ($LASTEXITCODE) { throw 'makeappx pack failed' }
        & "$PSScriptRoot/Save-Checksums.ps1" -Folder $out -Version $ver -Name (Split-Path $msixOut -Leaf)
        $hash = (Get-FileHash -LiteralPath $msixOut -Algorithm SHA256).Hash.ToLowerInvariant()
        Write-Output "MSIX created: $msixOut"
        Write-Output "SHA-256: $hash"
    } else {
        Write-Output "MSIX payload staged cleanly at: $payload"
        Write-Output "Install the Windows 10/11 SDK (makeappx.exe) or run on GitHub Actions windows-2025 to pack $msixOut"
    }
} finally {
    dotnet restore --force-evaluate | Out-Null
    Pop-Location
}
