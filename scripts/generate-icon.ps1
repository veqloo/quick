# scripts/generate-icon.ps1
# Generates the Veqlo Quick icon (package\VeqloQuick.ico) and the sparse
# package logo PNGs from drawing code, so the repo needs no binary icon
# source and the artwork always matches the app's blue accent.
# Design: blue squircle, white "V", small lime dot. Original artwork.

param(
    [string]$PackageDir = (Join-Path (Split-Path -Parent $PSScriptRoot) "package")
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

function New-IconBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size,
        ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)

    # Squircle background with a diagonal blue gradient
    $inset = [Math]::Max(1, [int]($size * 0.04))
    $rect = New-Object System.Drawing.RectangleF $inset, $inset,
        ($size - 2 * $inset), ($size - 2 * $inset)
    $radius = $size * 0.24
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $radius * 2
    $path.AddArc($rect.X, $rect.Y, $d, $d, 180, 90)
    $path.AddArc($rect.Right - $d, $rect.Y, $d, $d, 270, 90)
    $path.AddArc($rect.Right - $d, $rect.Bottom - $d, $d, $d, 0, 90)
    $path.AddArc($rect.X, $rect.Bottom - $d, $d, $d, 90, 90)
    $path.CloseFigure()

    $top = [System.Drawing.Color]::FromArgb(255, 10, 132, 255)   # #0A84FF
    $bottom = [System.Drawing.Color]::FromArgb(255, 0, 85, 212)  # #0055D4
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush `
        $rect, $top, $bottom, 45.0
    $g.FillPath($brush, $path)
    $brush.Dispose()
    $path.Dispose()

    # White V
    $penWidth = [Math]::Max(1.5, $size * 0.115)
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), $penWidth
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $points = @(
        (New-Object System.Drawing.PointF ($size * 0.29), ($size * 0.27)),
        (New-Object System.Drawing.PointF ($size * 0.50), ($size * 0.73)),
        (New-Object System.Drawing.PointF ($size * 0.71), ($size * 0.27))
    )
    $g.DrawLines($pen, $points)
    $pen.Dispose()

    # Lime dot, bottom right
    if ($size -ge 32) {
        $dotR = $size * 0.062
        $dotBrush = New-Object System.Drawing.SolidBrush `
            ([System.Drawing.Color]::FromArgb(255, 205, 251, 71)) # #CDFB47
        $g.FillEllipse($dotBrush,
            ($size * 0.735 - $dotR), ($size * 0.715 - $dotR),
            ($dotR * 2), ($dotR * 2))
        $dotBrush.Dispose()
    }

    $g.Dispose()
    return $bmp
}

function Save-Png([int]$size, [string]$path) {
    $bmp = New-IconBitmap $size
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

if (-not (Test-Path $PackageDir)) {
    New-Item -ItemType Directory -Path $PackageDir -Force | Out-Null
}
$assetsDir = Join-Path $PackageDir "Assets"
if (-not (Test-Path $assetsDir)) {
    New-Item -ItemType Directory -Path $assetsDir -Force | Out-Null
}

Save-Png 150 (Join-Path $assetsDir "Square150x150Logo.png")
Save-Png 44  (Join-Path $assetsDir "Square44x44Logo.png")
Save-Png 50  (Join-Path $assetsDir "StoreLogo.png")

# Multi-resolution .ico with PNG-compressed entries (Vista+ style).
$sizes = @(16, 24, 32, 48, 64, 128, 256)
$pngs = @()
foreach ($size in $sizes) {
    $bmp = New-IconBitmap $size
    $stream = New-Object System.IO.MemoryStream
    $bmp.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += , $stream.ToArray()
    $stream.Dispose()
    $bmp.Dispose()
}

$icoPath = Join-Path $PackageDir "VeqloQuick.ico"
$file = [System.IO.File]::Create($icoPath)
$writer = New-Object System.IO.BinaryWriter $file
$writer.Write([uint16]0)            # reserved
$writer.Write([uint16]1)            # icon type
$writer.Write([uint16]$sizes.Count) # image count

$offset = 6 + (16 * $sizes.Count)
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $size = $sizes[$i]
    $writer.Write([byte]($(if ($size -ge 256) { 0 } else { $size })))
    $writer.Write([byte]($(if ($size -ge 256) { 0 } else { $size })))
    $writer.Write([byte]0)          # color count
    $writer.Write([byte]0)          # reserved
    $writer.Write([uint16]1)        # color planes
    $writer.Write([uint16]32)       # bits per pixel
    $writer.Write([uint32]$pngs[$i].Length)
    $writer.Write([uint32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($png in $pngs) {
    $writer.Write($png)
}
$writer.Flush()
$writer.Close()
$file.Close()

Write-Host "[OK] Icon generated: $icoPath" -ForegroundColor Green
