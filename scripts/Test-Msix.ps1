#requires -Version 7.0
# Inspect the unsigned Store submission without registering or installing it. Its program runs from a temporary copy.
param(
    [string]$Path,
    [string]$IdentityName = 'Nirela.Cromaleta',
    [string]$Publisher = 'CN=3FBA1171-022C-4DC1-9817-69E74947FF5B'
)
$ErrorActionPreference = 'Stop'
$version = ([xml](Get-Content "$PSScriptRoot/../Directory.Build.props" -Raw)).Project.PropertyGroup.Version.Trim()
if (!$Path) { $Path = "$PSScriptRoot/../artifacts/Cromaleta-$version-win-x64.msix" }
$package = [IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $Path).ProviderPath)
try {
    foreach ($name in @('AppxManifest.xml', 'AppxBlockMap.xml', 'Cromaleta.exe', 'cromactl.exe',
        'Cromaleta.dll', 'cromactl.dll', 'LICENSE', 'THIRD_PARTY.md', 'es/PresentationFramework.resources.dll',
        'zh-Hans/PresentationFramework.resources.dll', 'resources.pri',
        'Assets/Square44x44Logo.targetsize-24_altform-unplated.png', 'Assets/Square44x44Logo.targetsize-32_altform-unplated.png',
        'Assets/Square44x44Logo.targetsize-256_altform-unplated.png', 'Assets/Square44x44Logo.targetsize-32_altform-lightunplated.png')) {
        if ($package.GetEntry($name).Length -le 0) { throw "Missing or empty MSIX entry: $name" }
    }
    $stream = $package.GetEntry('AppxManifest.xml').Open()
    $xml = [xml]::new()
    $xml.XmlResolver = $null
    try { $xml.Load($stream) } finally { $stream.Dispose() }
    $manifest = $xml.Package
    $id = $manifest.Identity
    if ($id.Name -cne $IdentityName -or $id.Publisher -cne $Publisher -or
        $id.Version -ne "$version.0" -or $id.ProcessorArchitecture -ne 'x64') {
        throw "Unexpected MSIX identity, version or architecture (expected $IdentityName $version.0 x64)"
    }
    $target = $manifest.Dependencies.TargetDeviceFamily
    if ($target.Name -ne 'Windows.Desktop' -or $target.MinVersion -ne '10.0.17763.0') {
        throw 'Unexpected Windows compatibility in Store manifest'
    }
    foreach ($language in 'es-ES','en-US','zh-CN') {
        if ($language -notin $manifest.Resources.Resource.Language) { throw "Missing language: $language" }
    }
    $app = $manifest.Applications.Application
    $alias = @($app.Extensions.Extension | Where-Object { $_.Category -eq 'windows.appExecutionAlias' })
    if ($app.Executable -ne 'Cromaleta.exe' -or $alias.Count -ne 1 -or
        $alias[0].Executable -ne 'cromactl.exe' -or $alias[0].AppExecutionAlias.ExecutionAlias.Alias -ne 'cromactl.exe') {
        throw 'Missing Store app entry point or CLI alias'
    }
    $visual = $app.VisualElements
    foreach ($logo in $manifest.Properties.Logo, $visual.Square44x44Logo,
        $visual.Square150x150Logo, $visual.DefaultTile.Wide310x150Logo) {
        if (!$logo -or $package.GetEntry($logo.Replace('\','/')).Length -le 0) { throw "Missing tile: $logo" }
    }
    "MSIX $($id.Version) x64, identity, manifest, CLI alias, resources and logos verified"
    $lab = [IO.Directory]::CreateTempSubdirectory('Cromaleta-msix-check-').FullName
    [IO.Compression.ZipFileExtensions]::ExtractToDirectory($package, $lab)
    $run = Start-Process -FilePath "$lab/Cromaleta.exe" -ArgumentList '--page-test' -WindowStyle Hidden -PassThru
    if (!$run.WaitForExit(45000)) { $run.Kill(); throw 'Timeout opening the pages of the Store package' }
    if ($run.ExitCode -ne 0) { throw "A page of the Store package failed: $($run.ExitCode)" }
    if ($lab.StartsWith((Join-Path ([IO.Path]::GetTempPath()) 'Cromaleta-msix-check-'), [StringComparison]::OrdinalIgnoreCase)) {
        Remove-Item -LiteralPath $lab -Recurse -Force
    }
    'Every page and studio tool opened from the Store package'
} finally {
    $package.Dispose()
}
