# tests/TestHeadlessCli.ps1
# End-to-end smoke test of the real executable in headless mode:
# convert, compress, resize and inspect a generated image and verify
# exit codes and output files. No simulated engine logic.

param(
    [string]$ExePath = (Join-Path (Split-Path -Parent $PSScriptRoot) "package\VeqloQuick.exe")
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $ExePath)) {
    throw "VeqloQuick.exe not found at $ExePath. Run scripts\build.ps1 first."
}

$workDir = Join-Path ([System.IO.Path]::GetTempPath()) ("VeqloQuick_CliTest_" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $workDir -Force | Out-Null

function Invoke-Quick {
    param([string[]]$Arguments)
    & $ExePath @Arguments
    return $LASTEXITCODE
}

try {
    Add-Type -AssemblyName System.Drawing
    $sample = Join-Path $workDir "sample photo.jpg"
    $bmp = New-Object System.Drawing.Bitmap 640, 480
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::CornflowerBlue)
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), 3
    for ($i = 0; $i -lt 20; $i++) {
        $g.DrawLine($pen, ($i * 32), 0, ($i * 32), 480)
    }
    $g.Dispose()
    $bmp.Save($sample, [System.Drawing.Imaging.ImageFormat]::Jpeg)
    $bmp.Dispose()

    Write-Host "Test 1: convert JPG -> PNG" -ForegroundColor Yellow
    $code = Invoke-Quick @("convert", "--headless", "--to", "png", "--input", $sample)
    if ($code -ne 0) { throw "convert exited with $code" }
    $png = Join-Path $workDir "sample photo.png"
    if (-not (Test-Path $png)) { throw "PNG output missing" }
    $bytes = [System.IO.File]::ReadAllBytes($png)[0..3]
    if ($bytes[0] -ne 0x89 -or $bytes[1] -ne 0x50) { throw "PNG signature invalid" }
    Write-Host "[PASS] convert" -ForegroundColor Green

    Write-Host "Test 2: convert JPG -> WebP" -ForegroundColor Yellow
    $code = Invoke-Quick @("convert", "--headless", "--to", "webp", "--quality", "80", "--input", $sample)
    if ($code -ne 0) { throw "webp convert exited with $code" }
    if (-not (Test-Path (Join-Path $workDir "sample photo.webp"))) { throw "WebP output missing" }
    Write-Host "[PASS] webp" -ForegroundColor Green

    Write-Host "Test 3: compress" -ForegroundColor Yellow
    $code = Invoke-Quick @("compress", "--headless", "--quality", "60", "--input", $sample)
    if ($code -ne 0) { throw "compress exited with $code" }
    if (-not (Test-Path (Join-Path $workDir "sample photo_compressed.jpg"))) { throw "Compressed output missing" }
    Write-Host "[PASS] compress" -ForegroundColor Green

    Write-Host "Test 4: resize fit 320x320" -ForegroundColor Yellow
    $code = Invoke-Quick @("resize", "--headless", "--width", "320", "--height", "320", "--fit", "fit", "--input", $sample)
    if ($code -ne 0) { throw "resize exited with $code" }
    $resized = Join-Path $workDir "sample photo_320x240.jpg"
    if (-not (Test-Path $resized)) { throw "Resized output missing (expected 320x240 name)" }
    Write-Host "[PASS] resize" -ForegroundColor Green

    Write-Host "Test 5: inspect" -ForegroundColor Yellow
    $code = Invoke-Quick @("inspect", "--headless", "--input", $sample)
    if ($code -ne 0) { throw "inspect exited with $code" }
    Write-Host "[PASS] inspect" -ForegroundColor Green

    Write-Host "Test 6: corrupt file fails with exit code 1" -ForegroundColor Yellow
    $corrupt = Join-Path $workDir "corrupt.png"
    [System.IO.File]::WriteAllText($corrupt, "not an image")
    $code = Invoke-Quick @("convert", "--headless", "--to", "jpg", "--input", $corrupt)
    if ($code -ne 1) { throw "corrupt convert should exit 1, got $code" }
    Write-Host "[PASS] corrupt rejected" -ForegroundColor Green

    Write-Host "`nAll headless CLI tests passed." -ForegroundColor Cyan
}
finally {
    Remove-Item -Path $workDir -Recurse -Force -ErrorAction SilentlyContinue
}
