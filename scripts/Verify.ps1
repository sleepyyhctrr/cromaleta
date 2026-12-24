#requires -Version 7.0
<#
Compila Cromaleta en Release, descubre las clases de prueba y ejecuta en paralelo
(como máximo 6 procesos a la vez) las 4 particiones de pruebas y los modos de QA,
cada uno en su propio subdirectorio dentro de artifacts/verify/<fecha-hora>.
-QaModes permite sustituir la lista de modos, por ejemplo para comprobar fallos.
#>
[CmdletBinding()]
param(
    [string[]]$QaModes = @(
        '--main-a', '--main-b', '--v03', '--launch100', '--atelier-a', '--atelier-b', '--atelier-c',
        '--verify-ui', '--design-update', '--verify-accent', '--zh', '--matter', '--time', '--image', '--wardrobe', '--photo', '--folders'
    )
)

$ErrorActionPreference = 'Stop'
try { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8 } catch { }
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path

# El SDK vive en ~/.dotnet; se añade solo al entorno de este proceso.
$dotnetHome = Join-Path $env:USERPROFILE '.dotnet'
if (Test-Path -LiteralPath (Join-Path $dotnetHome 'dotnet.exe')) {
    $env:DOTNET_ROOT = $dotnetHome
    $env:PATH = "$dotnetHome;$env:PATH"
}
$dotnet = (Get-Command dotnet -ErrorAction Stop).Source

function Invoke-ToolCapture {
    param(
        [Parameter(Mandatory)][string]$File,
        [Parameter(Mandatory)][string[]]$Arguments,
        [Parameter(Mandatory)][string]$WorkDir
    )
    $psi = [System.Diagnostics.ProcessStartInfo]::new()
    $psi.FileName = $File
    foreach ($argument in $Arguments) { $psi.ArgumentList.Add($argument) }
    $psi.WorkingDirectory = $WorkDir
    $psi.UseShellExecute = $false
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.CreateNoWindow = $true
    $process = [System.Diagnostics.Process]::Start($psi)
    $stdout = $process.StandardOutput.ReadToEndAsync()
    $stderr = $process.StandardError.ReadToEndAsync()
    $process.WaitForExit()
    $out = $stdout.GetAwaiter().GetResult()
    $err = $stderr.GetAwaiter().GetResult()
    $code = $process.ExitCode
    $process.Dispose()
    return [pscustomobject]@{ ExitCode = $code; StdOut = $out; StdErr = $err }
}

$exitCode = 0
Push-Location -LiteralPath $root
try {
    & $dotnet build 'Cromaleta.slnx' -c Release -warnaserror --nologo -v minimal
    if ($LASTEXITCODE -ne 0) { throw "La compilación falló con código $LASTEXITCODE." }

    $testExe = Join-Path $root 'tests/Studio.Tests/bin/Release/net10.0-windows/Studio.Tests.exe'
    $qaExe = Join-Path $root 'tools/Studio.QA/bin/Release/net10.0-windows/Studio.QA.exe'
    foreach ($tool in @($testExe, $qaExe)) {
        if (-not (Test-Path -LiteralPath $tool)) { throw "No se encontró el ejecutable: $tool" }
    }

    # Descubrir clases y número total de pruebas (incluidas las teorías).
    $classRun = Invoke-ToolCapture -File $testExe -Arguments @('-list', 'classes', '-noColor') -WorkDir $root
    if ($classRun.ExitCode -ne 0) { throw "Falló el descubrimiento de clases (código $($classRun.ExitCode)): $($classRun.StdErr.Trim())" }
    $classes = @($classRun.StdOut -split '\r?\n' |
        ForEach-Object { $_.Trim() } |
        Where-Object { $_ -and $_ -notmatch '\s' })
    if ($classes.Count -eq 0) { throw 'No se descubrió ninguna clase de pruebas.' }

    $testRun = Invoke-ToolCapture -File $testExe -Arguments @('-list', 'tests', '-preEnumerateTheories', '-noColor') -WorkDir $root
    if ($testRun.ExitCode -ne 0) { throw "Falló el descubrimiento de pruebas (código $($testRun.ExitCode)): $($testRun.StdErr.Trim())" }
    $testLines = @($testRun.StdOut -split '\r?\n' |
        ForEach-Object { $_.Trim() } |
        Where-Object { $_ -and $_ -notmatch '^xUnit\.net ' })
    $discoveredTests = $testLines.Count
    if ($discoveredTests -eq 0) { throw 'No se descubrió ninguna prueba.' }

    $classCounts = @{}
    foreach ($class in $classes) { $classCounts[$class] = 0 }
    $classOrder = @($classes | Sort-Object -Property @{ Expression = { $_.Length }; Descending = $true })
    $unmatched = 0
    foreach ($line in $testLines) {
        $found = $false
        foreach ($class in $classOrder) {
            if ($line.StartsWith($class + '.', [System.StringComparison]::Ordinal)) {
                $classCounts[$class]++
                $found = $true
                break
            }
        }
        if (-not $found) { $unmatched++ }
    }
    if ($unmatched -gt 0) { throw "No se pudieron asociar $unmatched pruebas descubiertas a su clase." }

    # Reparto equilibrado de las clases descubiertas en 4 grupos.
    $groupCount = 4
    $groups = [System.Collections.Generic.List[object]]::new()
    for ($i = 0; $i -lt $groupCount; $i++) {
        $groups.Add([System.Collections.Generic.List[string]]::new())
    }
    $loads = [int[]]::new($groupCount)
    # Las que matan procesos o levantan varios pesan más que su número. Solo afecta al reparto, no a lo que se ejecuta.
    $cost = @{}
    foreach ($class in $classes) { $cost[$class] = $classCounts[$class] * $(if ($class -match 'Deaths$') { 8 } elseif ($class -match '\.Change\w*Tests$') { 5 } else { 1 }) }
    $sortedClasses = @($classes | Sort-Object -Property @{ Expression = { $cost[$_] }; Descending = $true }, @{ Expression = { $_ }; Descending = $false })
    # Las que miden tiempos van solas, al final.
    $speedClasses = [string[]]@($classes | Where-Object { $_ -match 'SpeedTests$' })
    foreach ($class in ($sortedClasses | Where-Object { $speedClasses -notcontains $_ })) {
        $best = 0
        for ($i = 1; $i -lt $groupCount; $i++) {
            if ($loads[$i] -lt $loads[$best]) { $best = $i }
        }
        $groups[$best].Add($class)
        $loads[$best] += $cost[$class]
    }
    if (@($groups | Where-Object { $_.Count -eq 0 }).Count -gt 0) {
        throw "Se necesitan al menos $groupCount clases de prueba para repartirlas en $groupCount procesos."
    }

    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
    $verifyBase = Join-Path $root 'artifacts/verify'
    $runDir = Join-Path $verifyBase $stamp
    $suffix = 1
    while (Test-Path -LiteralPath $runDir) {
        $runDir = Join-Path $verifyBase ("$stamp-$suffix")
        $suffix++
    }
    [void][System.IO.Directory]::CreateDirectory($runDir)
    Write-Host "Directorio de verificación: $runDir"

    $parts = [System.Collections.Generic.List[object]]::new()
    $order = 0
    for ($g = 0; $g -lt $groupCount; $g++) {
        $groupNumber = $g + 1
        $argsList = [System.Collections.Generic.List[string]]::new()
        foreach ($class in $groups[$g]) {
            $argsList.Add('-class')
            $argsList.Add($class)
        }
        $argsList.Add('-noColor')
        $argsList.Add('-noLogo')
        $order++
        $parts.Add([pscustomobject]@{
            Label = "tests-$groupNumber"
            Kind = 'Tests'
            ClassList = [string[]]$groups[$g].ToArray()
            File = $testExe
            Arguments = [string[]]$argsList.ToArray()
            WorkDir = Join-Path $runDir "tests-$groupNumber"
            Order = $order
        })
        Write-Host ("tests-{0} ({1} pruebas): {2}" -f $groupNumber, $loads[$g], (($groups[$g] | Sort-Object) -join ', '))
    }

    if ($speedClasses.Count -gt 0) {
        $speedArgs = [System.Collections.Generic.List[string]]::new()
        foreach ($class in $speedClasses) { $speedArgs.Add('-class'); $speedArgs.Add($class) }
        $speedArgs.Add('-noColor'); $speedArgs.Add('-noLogo')
        $parts.Add([pscustomobject]@{
            Label = 'tests-tiempos'; Kind = 'Tests'; ClassList = $speedClasses; File = $testExe
            Arguments = [string[]]$speedArgs.ToArray(); WorkDir = Join-Path $runDir 'tests-tiempos'; Order = 1000
        })
        Write-Host ("tests-tiempos (solas, al final): {0}" -f ($speedClasses -join ', '))
    }

    $qaNumber = 0
    foreach ($mode in $QaModes) {
        if ([string]::IsNullOrWhiteSpace($mode)) { throw 'El parámetro -QaModes contiene un modo vacío.' }
        $qaNumber++
        $slug = ($mode -replace '^--', '') -replace '[^A-Za-z0-9_.-]', '_'
        if ([string]::IsNullOrWhiteSpace($slug)) { $slug = 'mode' }
        $dirName = 'qa-{0:D2}-{1}' -f $qaNumber, $slug
        $order++
        $parts.Add([pscustomobject]@{
            Label = $mode
            Kind = 'QA'
            ClassList = $null
            File = $qaExe
            Arguments = [string[]]@($mode)
            WorkDir = Join-Path $runDir $dirName
            Order = $order
        })
    }
    foreach ($part in $parts) {
        [void][System.IO.Directory]::CreateDirectory($part.WorkDir)
    }

    $maxRunning = 8
    $timeoutMs = 240 * 1000
    $queue = [System.Collections.Queue]::new()
    foreach ($part in ($parts | Sort-Object Order)) { $queue.Enqueue($part) }
    $running = [System.Collections.Generic.List[object]]::new()
    $results = [System.Collections.Generic.List[object]]::new()
    $summaryPattern = '(?m)^\s*\S+\s+Total:\s*(\d+),\s*Errors:\s*(\d+),\s*Failed:\s*(\d+),\s*Skipped:\s*(\d+),\s*Not Run:\s*(\d+)'

    while ($queue.Count -gt 0 -or $running.Count -gt 0) {
        while ($running.Count -lt $maxRunning -and $queue.Count -gt 0) {
            if ($queue.Peek().Order -eq 1000 -and $running.Count -gt 0) { break }
            $part = [pscustomobject]$queue.Dequeue()
            $psi = [System.Diagnostics.ProcessStartInfo]::new()
            $psi.FileName = $part.File
            foreach ($argument in $part.Arguments) { $psi.ArgumentList.Add($argument) }
            $psi.WorkingDirectory = $part.WorkDir
            $psi.UseShellExecute = $false
            $psi.RedirectStandardOutput = $true
            $psi.RedirectStandardError = $true
            $psi.CreateNoWindow = $true
            $process = [System.Diagnostics.Process]::Start($psi)
            if ($null -eq $process) { throw "No se pudo iniciar $($part.Label)." }
            $running.Add([pscustomobject]@{
                Part = $part
                Process = $process
                StdOut = $process.StandardOutput.ReadToEndAsync()
                StdErr = $process.StandardError.ReadToEndAsync()
                Clock = [System.Diagnostics.Stopwatch]::StartNew()
            })
        }

        $finishedAny = $false
        for ($i = $running.Count - 1; $i -ge 0; $i--) {
            $item = $running[$i]
            $timedOut = $item.Clock.ElapsedMilliseconds -gt $timeoutMs
            if (-not $timedOut -and -not $item.Process.HasExited) { continue }
            if ($timedOut -and -not $item.Process.HasExited) {
                try { $item.Process.Kill($true) } catch { }
            }
            try { $item.Process.WaitForExit() } catch { }
            $item.Clock.Stop()
            $stdout = $item.StdOut.GetAwaiter().GetResult()
            $stderr = $item.StdErr.GetAwaiter().GetResult()
            $exitValue = if ($timedOut) { 'TIMEOUT' } else { $item.Process.ExitCode }
            try { $item.Process.Dispose() } catch { }
            $running.RemoveAt($i)

            $result = [pscustomobject]@{
                Label = $item.Part.Label
                Kind = $item.Part.Kind
                Order = $item.Part.Order
                ExitCode = $exitValue
                TimedOut = $timedOut
                Seconds = [math]::Round($item.Clock.Elapsed.TotalSeconds, 2)
                Total = $null
                Failed = $null
                Errors = $null
                Skipped = $null
                NotRun = $null
                HasSummary = $false
                Error = $null
                StdOut = $stdout
                StdErr = $stderr
                WorkDir = $item.Part.WorkDir
            }

            if ($timedOut) { $result.Error = 'Tiempo máximo de 240 s superado; proceso terminado.' }
            if ($item.Part.Kind -eq 'Tests') {
                $summaryMatches = [regex]::Matches($stdout, $summaryPattern)
                if ($summaryMatches.Count -ne 1) {
                    $result.Error = if ($summaryMatches.Count -eq 0) { 'Sin resumen de pruebas.' } else { 'Varios resúmenes de pruebas.' }
                } else {
                    $groupsMatch = $summaryMatches[0].Groups
                    $result.Total = [int]$groupsMatch[1].Value
                    $result.Errors = [int]$groupsMatch[2].Value
                    $result.Failed = [int]$groupsMatch[3].Value
                    $result.Skipped = [int]$groupsMatch[4].Value
                    $result.NotRun = [int]$groupsMatch[5].Value
                    $result.HasSummary = $true
                }
            }

            try {
                [System.IO.File]::WriteAllText((Join-Path $item.Part.WorkDir 'stdout.log'), $stdout, [System.Text.Encoding]::UTF8)
                [System.IO.File]::WriteAllText((Join-Path $item.Part.WorkDir 'stderr.log'), $stderr, [System.Text.Encoding]::UTF8)
            } catch { }

            $results.Add($result)
            $finishedAny = $true
            Write-Host ("[fin] {0} · código {1} · {2:F2} s" -f $result.Label, $result.ExitCode, $result.Seconds)
        }
        if (-not $finishedAny) { Start-Sleep -Milliseconds 100 }
    }

    $sortedResults = @($results | Sort-Object Order)
    $failedParts = [System.Collections.Generic.List[object]]::new()
    foreach ($r in $sortedResults) {
        $ok = (-not $r.TimedOut) -and ("$($r.ExitCode)" -eq '0')
        if ($r.Kind -eq 'Tests') {
            $ok = $ok -and $r.HasSummary -and $r.Errors -eq 0 -and $r.Failed -eq 0 -and $r.Skipped -eq 0 -and $r.NotRun -eq 0
        }
        if (-not $ok) { $failedParts.Add($r) }
    }

    $testResults = @($sortedResults | Where-Object { $_.Kind -eq 'Tests' })
    $withSummary = @($testResults | Where-Object { $_.HasSummary })
    $sumTotal = if ($withSummary.Count -gt 0) { [int](($withSummary | Measure-Object -Property Total -Sum).Sum) } else { 0 }
    $sumFailed = if ($withSummary.Count -gt 0) { [int](($withSummary | Measure-Object -Property Failed -Sum).Sum) } else { 0 }
    $sumErrors = if ($withSummary.Count -gt 0) { [int](($withSummary | Measure-Object -Property Errors -Sum).Sum) } else { 0 }
    $sumSkipped = if ($withSummary.Count -gt 0) { [int](($withSummary | Measure-Object -Property Skipped -Sum).Sum) } else { 0 }
    $sumNotRun = if ($withSummary.Count -gt 0) { [int](($withSummary | Measure-Object -Property NotRun -Sum).Sum) } else { 0 }
    $sumExecuted = if ($withSummary.Count -gt 0) {
        [int](($withSummary | ForEach-Object { $_.Total - $_.Skipped - $_.NotRun } | Measure-Object -Sum).Sum)
    } else { 0 }

    $failure = $failedParts.Count -gt 0
    $totalsMismatch = ($withSummary.Count -ne $testResults.Count) -or ($sumTotal -ne $discoveredTests) -or ($sumExecuted -ne $discoveredTests)
    if ($testResults.Count -ne $groupCount + [int]($speedClasses.Count -gt 0)) { $totalsMismatch = $true }
    if ($totalsMismatch) { $failure = $true }

    if ($failedParts.Count -gt 0) {
        foreach ($r in $failedParts) {
            Write-Host ("--- FALLO {0} (código {1}) ---" -f $r.Label, $r.ExitCode)
            if ($r.Error) { Write-Host $r.Error }
            $lines = @($r.StdErr -split '\r?\n' | Where-Object { $_.Trim() } | Select-Object -Last 12)
            if ($lines.Count -eq 0) {
                $lines = @($r.StdOut -split '\r?\n' | Where-Object { $_.Trim() } | Select-Object -Last 12)
            }
            foreach ($line in $lines) { Write-Host $line }
        }
    }
    if ($withSummary.Count -ne $testResults.Count) {
        Write-Host "Hay particiones de pruebas sin resumen: $($testResults.Count - $withSummary.Count)."
    }
    if ($sumTotal -ne $discoveredTests -or $sumExecuted -ne $discoveredTests) {
        Write-Host ("Desajuste de pruebas: descubiertas {0}, total en resúmenes {1}, ejecutadas {2}." -f $discoveredTests, $sumTotal, $sumExecuted)
    }

    $rows = foreach ($r in $sortedResults) {
        if ($r.Kind -eq 'Tests' -and $r.HasSummary) {
            [pscustomobject]@{
                Parte = $r.Label
                Código = $r.ExitCode
                Segundos = $r.Seconds
                Total = $r.Total
                Fallos = $r.Failed
                Errores = $r.Errors
                Omitidas = $r.Skipped
            }
        } else {
            [pscustomobject]@{
                Parte = $r.Label
                Código = $r.ExitCode
                Segundos = $r.Seconds
                Total = '-'
                Fallos = '-'
                Errores = '-'
                Omitidas = '-'
            }
        }
    }
    ($rows | Format-Table -AutoSize | Out-String -Width 200).TrimEnd() | Write-Host
    Write-Host ("Pruebas descubiertas: {0} · ejecutadas: {1} · total: {2} · fallos: {3} · errores: {4} · omitidas: {5} · no ejecutadas: {6}" -f `
        $discoveredTests, $sumExecuted, $sumTotal, $sumFailed, $sumErrors, $sumSkipped, $sumNotRun)
    if ($failure) {
        Write-Host 'VERIFICACIÓN FALLIDA'
        $exitCode = 1
    } else {
        Write-Host 'VERIFICACIÓN CORRECTA'
        $exitCode = 0
    }
} catch {
    [Console]::Error.WriteLine("Verificación interrumpida: $($_.Exception.Message)")
    $exitCode = 1
} finally {
    Pop-Location
}
exit $exitCode
