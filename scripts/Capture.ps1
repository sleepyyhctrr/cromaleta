#requires -Version 7.0
$ErrorActionPreference='Stop'
Push-Location (Resolve-Path "$PSScriptRoot/..")
try {
    dotnet run --project tools/Studio.QA -c Release
    if ($LASTEXITCODE) {throw 'QA'}
    foreach ($name in 'library','light','editor','layers','small','library-zh') {
        Copy-Item -LiteralPath "artifacts/qa/$name.png" -Destination "docs/images/$name.png"
    }
    $frames = 'library','photo','garden','editor','angle','glass','layers','moved','list','light'
    $timeline = foreach ($frame in $frames) {
        "file '$frame.png'"
        'duration 1.15'
    }
    ($timeline + "file 'light.png'") | Set-Content artifacts/qa/demo.txt -Encoding ascii
    ffmpeg -y -hide_banner -loglevel error -f concat -safe 1 -i artifacts/qa/demo.txt -filter_complex 'fps=4,scale=960:-1:flags=lanczos,split[a][b];[a]palettegen=stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=3' -loop 0 docs/images/demo.gif
    if ($LASTEXITCODE) {throw 'FFmpeg'}
} finally {Pop-Location}
