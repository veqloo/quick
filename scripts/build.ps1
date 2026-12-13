# scripts/build.ps1
# Builds Veqlo Quick 1.3.0:
#   package\VeqloQuick.exe       (WPF app: Convert / Compress / Resize / Inspect)
#   package\VeqloQuickShell.dll  (C++ COM shell extension for Windows 11 menu)
#   tests\*.exe                  (engine + COM test runners)
#   VeqloQuickSetup.exe          (standalone installer with embedded payload)
#
# Prerequisites: Windows 10/11 x64, .NET Framework 4.8 compiler (ships with
# Windows), MinGW-w64 g++ on PATH (or MSYS2 at C:\msys64).

param(
    [switch]$SkipInstaller,
    [switch]$SkipTests
)

$ErrorActionPreference = "Stop"
$Version = "1.3.0"

Write-Host "=============================================" -ForegroundColor Cyan
Write-Host "   Building Veqlo Quick $Version" -ForegroundColor Cyan
Write-Host "=============================================" -ForegroundColor Cyan

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path -Parent $scriptDir
$packageDir = Join-Path $projectRoot "package"
if (-not (Test-Path $packageDir)) {
    New-Item -ItemType Directory -Path $packageDir -Force | Out-Null
}

$cscPath = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $cscPath)) {
    throw ".NET Framework compiler not found at $cscPath. Install .NET Framework 4.8."
}
$frameworkDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpfCore = Join-Path $frameworkDir "WPF\PresentationCore.dll"
$wpfFramework = Join-Path $frameworkDir "WPF\PresentationFramework.dll"
$wpfBase = Join-Path $frameworkDir "WPF\WindowsBase.dll"

function Find-Gpp {
    $cmd = Get-Command "g++.exe" -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $candidates = @(
        "C:\msys64\ucrt64\bin\g++.exe",
        "C:\msys64\mingw64\bin\g++.exe",
        "C:\mingw64\bin\g++.exe",
        "C:\Program Files\mingw-w64\bin\g++.exe"
    )
    foreach ($candidate in $candidates) {
        if (Test-Path $candidate) { return $candidate }
    }
    return $null
}

# 0. Icon + package logos (generated, not committed as binary source)
Write-Host "[0/4] Generating icon..." -ForegroundColor Yellow
& (Join-Path $scriptDir "generate-icon.ps1") -PackageDir $packageDir
$iconPath = Join-Path $packageDir "VeqloQuick.ico"

# 1. WPF application
Write-Host "[1/4] Compiling VeqloQuick.exe..." -ForegroundColor Yellow
$appOut = Join-Path $packageDir "VeqloQuick.exe"
$appSources = @(
    "src\app\AssemblyInfo.cs",
    "src\app\ImageEngine.cs",
    "src\app\WicImageDecoder.cs",
    "src\app\Spring.cs",
    "src\app\WpfTheme.cs",
    "src\app\UserSettings.cs",
    "src\app\FolderPicker.cs",
    "src\app\QuickWindow.cs",
    "src\app\ConvertWindow.cs",
    "src\app\CompressWindow.cs",
    "src\app\ResizeWindow.cs",
    "src\app\InspectWindow.cs",
    "src\app\Program.cs"
) | ForEach-Object { Join-Path $projectRoot $_ }

& $cscPath /nologo /target:winexe /platform:x64 /optimize+ `
    /out:$appOut /win32icon:$iconPath `
    /win32manifest:(Join-Path $projectRoot "src\app\app.manifest") `
    /r:System.dll,System.Drawing.dll,$wpfCore,$wpfFramework,$wpfBase,System.Xaml.dll `
    @appSources
if ($LASTEXITCODE -ne 0) { throw "Failed to compile VeqloQuick.exe" }
Write-Host "[OK] VeqloQuick.exe ($((Get-Item $appOut).Length) bytes)" -ForegroundColor Green

# 2. Shell extension DLL
Write-Host "[2/4] Compiling VeqloQuickShell.dll..." -ForegroundColor Yellow
$gpp = Find-Gpp
if (-not $gpp) {
    throw "MinGW-w64 g++ not found. Install MSYS2 (https://www.msys2.org) and add ucrt64\bin to PATH, or install MinGW-w64."
}
$shellSrcDir = Join-Path $projectRoot "src\shell-extension"
$dllOut = Join-Path $packageDir "VeqloQuickShell.dll"
$cppFiles = @(
    (Join-Path $shellSrcDir "DllMain.cpp"),
    (Join-Path $shellSrcDir "ClassFactory.cpp"),
    (Join-Path $shellSrcDir "ExplorerCommand.cpp")
)
$defFile = Join-Path $shellSrcDir "ShellExtension.def"
$dumpMachine = (& $gpp -dumpmachine 2>$null)
if ($dumpMachine -notmatch "x86_64") {
    throw "g++ must be x86_64 MinGW-w64 (found target: $dumpMachine). A 32-bit DLL will not load in Explorer."
}

& $gpp -m64 -std=c++17 -O2 -shared -s -static -o $dllOut @cppFiles $defFile `
    -lshlwapi -lole32 -loleaut32 -luuid
if ($LASTEXITCODE -ne 0) { throw "Failed to compile VeqloQuickShell.dll" }
Write-Host "[OK] VeqloQuickShell.dll ($((Get-Item $dllOut).Length) bytes)" -ForegroundColor Green

# 3. Test runners
if (-not $SkipTests) {
    Write-Host "[3/4] Compiling test runners..." -ForegroundColor Yellow
    $engineTestsOut = Join-Path $projectRoot "tests\ComprehensiveEngineTests.exe"
    & $cscPath /nologo /target:exe /platform:x64 /optimize+ `
        /out:$engineTestsOut `
        /r:System.dll,System.Drawing.dll `
        (Join-Path $projectRoot "src\app\ImageEngine.cs") `
        (Join-Path $projectRoot "tests\ComprehensiveEngineTests.cs")
    if ($LASTEXITCODE -ne 0) { throw "Failed to compile ComprehensiveEngineTests.exe" }

    $comTestsOut = Join-Path $projectRoot "tests\TestComInterface.exe"
    & $cscPath /nologo /target:exe /platform:x64 /optimize+ `
        /out:$comTestsOut `
        /r:System.dll `
        (Join-Path $projectRoot "tests\TestComInterface.cs")
    if ($LASTEXITCODE -ne 0) { throw "Failed to compile TestComInterface.exe" }
    Write-Host "[OK] Test runners built" -ForegroundColor Green
} else {
    Write-Host "[3/4] Skipping test runners" -ForegroundColor DarkGray
}

# 4. Standalone installer with embedded payload
if (-not $SkipInstaller) {
    Write-Host "[4/4] Building VeqloQuickSetup.exe..." -ForegroundColor Yellow
    $tempZip = Join-Path $env:TEMP "veqlo_quick_payload.zip"
    if (Test-Path $tempZip) { Remove-Item $tempZip -Force }

    foreach ($required in @("VeqloQuick.exe", "VeqloQuickShell.dll", "AppxManifest.xml", "cwebp.exe", "dwebp.exe")) {
        if (-not (Test-Path (Join-Path $packageDir $required))) {
            throw "Installer payload is missing $required in $packageDir"
        }
    }
    Compress-Archive -Path (Join-Path $packageDir "*") -DestinationPath $tempZip -Force

    $setupSrc = Join-Path $projectRoot "installer\VeqloQuickSetup.cs"
    $setupOut = Join-Path $projectRoot "VeqloQuickSetup.exe"

    & $cscPath /nologo /target:winexe /platform:x64 /optimize+ `
        /out:$setupOut /win32icon:$iconPath `
        /win32manifest:(Join-Path $projectRoot "installer\app.manifest") `
        /r:System.dll,System.IO.Compression.dll,System.IO.Compression.FileSystem.dll,$wpfCore,$wpfFramework,$wpfBase,System.Xaml.dll `
        /resource:"$tempZip,VeqloQuickPayload" $setupSrc
    $setupExit = $LASTEXITCODE
    if (Test-Path $tempZip) { Remove-Item $tempZip -Force }
    if ($setupExit -ne 0) { throw "Failed to compile VeqloQuickSetup.exe" }
    Write-Host "[OK] VeqloQuickSetup.exe ($((Get-Item $setupOut).Length) bytes)" -ForegroundColor Green
} else {
    Write-Host "[4/4] Skipping installer" -ForegroundColor DarkGray
}

Write-Host "=============================================" -ForegroundColor Cyan
Write-Host "   Build complete: Veqlo Quick $Version" -ForegroundColor Green
Write-Host "=============================================" -ForegroundColor Cyan
