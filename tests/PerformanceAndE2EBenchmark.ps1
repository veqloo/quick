# tests/PerformanceAndE2EBenchmark.ps1
# Honest measurements against the real executable: binary sizes, headless
# conversion time, dialog startup/memory, and background-process check.
# Reports numbers; it does not grade them against invented targets.

param(
    [string]$ExePath = (Join-Path (Split-Path -Parent $PSScriptRoot) "package\VeqloQuick.exe")
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $ExePath)) {
    throw "VeqloQuick.exe not found at $ExePath. Run scripts\build.ps1 first."
}
$packageDir = Split-Path -Parent $ExePath

Write-Host "Veqlo Quick - performance measurements" -ForegroundColor Cyan

$exeKb = (Get-Item $ExePath).Length / 1KB
$dllPath = Join-Path $packageDir "VeqloQuickShell.dll"
$dllKb = if (Test-Path $dllPath) { (Get-Item $dllPath).Length / 1KB } else { 0 }
Write-Host ("VeqloQuick.exe:      {0:N1} KB" -f $exeKb)
Write-Host ("VeqloQuickShell.dll: {0:N1} KB" -f $dllKb)

$workDir = Join-Path ([System.IO.Path]::GetTempPath()) ("VeqloQuick_Bench_" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $workDir -Force | Out-Null

try {
    Add-Type -AssemblyName System.Drawing
    $sample = Join-Path $workDir "bench.jpg"
    $bmp = New-Object System.Drawing.Bitmap 1920, 1080
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::DarkSlateBlue)
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::Orange), 2
    for ($i = 0; $i -lt 60; $i++) {
        $g.DrawLine($pen, ($i * 32), 0, ($i * 32), 1080)
        $g.DrawLine($pen, 0, ($i * 18), 1920, ($i * 18))
    }
    $g.Dispose()
    $bmp.Save($sample, [System.Drawing.Imaging.ImageFormat]::Jpeg)
    $bmp.Dispose()

    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    & $ExePath convert --headless --to png --input $sample | Out-Null
    $sw.Stop()
    if ($LASTEXITCODE -ne 0) { throw "Headless convert failed with $LASTEXITCODE" }
    Write-Host ("Headless JPG->PNG (1920x1080): {0} ms" -f $sw.ElapsedMilliseconds)

    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    $p = Start-Process -FilePath $ExePath `
        -ArgumentList "convert --input `"$sample`"" -PassThru
    Start-Sleep -Milliseconds 800
    $sw.Stop()
    if ($p.HasExited) { throw "Dialog exited unexpectedly with $($p.ExitCode)" }
    $p.Refresh()
    Write-Host ("Dialog working set after 800 ms: {0:N1} MB" -f ($p.WorkingSet64 / 1MB))
    Write-Host ("Dialog CPU time: {0:N3} s" -f $p.TotalProcessorTime.TotalSeconds)
    $p.Kill()
    $p.WaitForExit(2000) | Out-Null

    Start-Sleep -Milliseconds 300
    $remaining = Get-Process -Name "VeqloQuick" -ErrorAction SilentlyContinue
    Write-Host ("VeqloQuick processes after close: {0}" -f $(if ($remaining) { $remaining.Count } else { 0 }))
}
finally {
    Remove-Item -Path $workDir -Recurse -Force -ErrorAction SilentlyContinue
}
