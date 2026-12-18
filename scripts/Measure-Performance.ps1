#requires -Version 7.0
# Compare two trusted, already built, Release trees with the same Studio.QA/Perf.cs.
[CmdletBinding(DefaultParameterSetName='Run')]
param(
    [Parameter(Mandatory, ParameterSetName='Run')][string]$Reference,
    [Parameter(Mandatory, ParameterSetName='Run')][string]$Candidate,
    [Parameter(ParameterSetName='Run')][ValidateRange(1,30)][int]$Pairs = 5,
    [Parameter(Mandatory, ParameterSetName='Read')][string]$Results
)
$ErrorActionPreference = 'Stop'
if ($PSCmdlet.ParameterSetName -eq 'Run') {
    $runner = 'tools/Studio.QA/bin/Release/net10.0-windows/Studio.QA.exe'
    $versions = @{before=(Resolve-Path -LiteralPath $Reference).Path; after=(Resolve-Path -LiteralPath $Candidate).Path}
    $harness = 'tools/Studio.QA/Perf.cs'
    if ((Get-FileHash "$Reference/$harness").Hash -ne (Get-FileHash "$Candidate/$harness").Hash) {
        throw 'Use the same Perf.cs on both sides.'
    }
    $Results = [IO.Directory]::CreateTempSubdirectory('Cromaleta-perf-').FullName
    $previous = $env:CROMALETA_BENCH_GPU
    Push-Location $Results
    try {
        $env:CROMALETA_BENCH_GPU = '1'
        foreach ($i in 1..$Pairs) {
            $order = if ($i % 2) { 'before','after' } else { 'after','before' }
            foreach ($tag in $order) {
                $file = "$Results/final-$tag-$i.jsonl"
                & "$($versions[$tag])/$runner" --perf *> $file
                if ($LASTEXITCODE) { throw "QA failed. See $file" }
            }
        }
    } finally {
        $env:CROMALETA_BENCH_GPU = $previous
        Pop-Location
    }
}
function Get-SampleMedian([double[]]$Values) {
    if (!$Values.Count) { throw 'Empty sample' }
    $sorted = $Values | Sort-Object
    $n = $Values.Count
    ($sorted[[math]::Floor(($n-1)/2)] + $sorted[[math]::Floor($n/2)]) / 2
}
$files = @(Get-ChildItem -LiteralPath $Results -Filter 'final-before-*.jsonl')
if (!$files.Count -or $files.Count -ne @(Get-ChildItem -LiteralPath $Results -Filter 'final-after-*.jsonl').Count) {
    throw 'Missing or unmatched benchmark runs.'
}
$signatures = [Collections.Generic.HashSet[string]]::new()
$measurements = foreach ($file in $files) {
    foreach ($side in 'before','after') {
        $raw = Get-Content -LiteralPath (Join-Path $Results $file.Name.Replace('before',$side)) | ConvertFrom-Json
        if ($raw[-1].name -ne 'afterSearch' -or $raw[0].name -ne 'firstFrame') { throw 'Incomplete run' }
        [void]$signatures.Add("$($raw[0].designs) $($raw[0].tier) $($raw[0].mode) $($raw.name -join ',')")
        foreach ($sample in ($raw | Group-Object name)) {
            foreach ($unit in 'ms','bytes','cpuMs','working','privateBytes','managed','handles','peak','missing') {
                if ($null -eq $sample.Group[0].$unit) { continue }
                [pscustomobject]@{
                    Name = $sample.Name
                    Metric = $unit
                    Side = $side
                    Value = Get-SampleMedian $sample.Group.$unit
                }
            }
        }
    }
}
if ($signatures.Count -ne 1) { throw 'Mismatched scenarios, catalogue or rendering mode.' }
Write-Host "$($files.Count) pairs in $Results"
foreach ($metric in ($measurements | Group-Object Name,Metric)) {
    $baseline = Get-SampleMedian ($metric.Group | Where-Object Side -eq before).Value
    $current = Get-SampleMedian ($metric.Group | Where-Object Side -eq after).Value
    [pscustomobject]@{
        Name = $metric.Group[0].Name
        Metric = $metric.Group[0].Metric
        Before = $baseline
        After = $current
        SavingPct = if ($baseline -gt 0) { [Math]::Round((1 - $current / $baseline) * 100, 2) }
    }
}
