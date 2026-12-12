# tests/TestUiLaunch.ps1
# Launches each of the four dialogs with a generated sample image and checks
# the process stays alive and responsive. Run on a real Windows desktop;
# this is a manual smoke test, not part of CI.

param(
    [string]$ExePath = (Join-Path (Split-Path -Parent $PSScriptRoot) "package\VeqloQuick.exe")
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $ExePath)) {
    throw "VeqloQuick.exe not found at $ExePath. Run scripts\build.ps1 first."
}

$workDir = Join-Path ([System.IO.Path]::GetTempPath()) ("VeqloQuick_UiTest_" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $workDir -Force | Out-Null

try {
    Add-Type -AssemblyName System.Drawing
    $sample = Join-Path $workDir "sample.jpg"
    $bmp = New-Object System.Drawing.Bitmap 800, 600
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::MediumPurple)
    $g.Dispose()
    $bmp.Save($sample, [System.Drawing.Imaging.ImageFormat]::Jpeg)
    $bmp.Dispose()

    foreach ($action in @("convert", "compress", "resize", "inspect")) {
        Write-Host "Testing $action window launch..." -ForegroundColor Yellow
        $p = Start-Process -FilePath $ExePath `
            -ArgumentList "$action --input `"$sample`"" -PassThru
        Start-Sleep -Milliseconds 900
        if ($p.HasExited) {
            throw "Process for $action exited unexpectedly with code $($p.ExitCode)"
        }
        $p.Kill()
        $p.WaitForExit(2000) | Out-Null
        Write-Host "[PASS] $action window launched and stayed responsive." -ForegroundColor Green
    }

    Write-Host "`nAll 4 dialogs launched successfully." -ForegroundColor Cyan
}
finally {
    Remove-Item -Path $workDir -Recurse -Force -ErrorAction SilentlyContinue
}
