# Veqlo Quick

**Convert, compress, resize and inspect images right from the File Explorer
right-click menu.** No uploads, no accounts, no ads, no tracking, no
background process. Your images never leave your computer.

By [Veqlo](https://veqlo.me) — simple software is a right.

## What it does

Right-click any image in File Explorer (JPG, PNG, WebP, GIF, BMP, TIFF,
ICO, and HEIC/AVIF when Windows has the codec — see below), choose
**Veqlo Quick**, then:

- **Convert** — to JPG, PNG, WebP, GIF, BMP, TIFF or ICO, with a real size
  estimate before you commit and transparency handling that does not turn
  into black halos. Converting to the same format names the copy
  `photo_converted.png`, so you can tell it apart.
- **Compress** — Light, Balanced, Maximum or **For web** presets (For web
  is quality 82 with camera/location data removed, both visible and
  changeable), a quality slider, or "fit under this many KB" and Veqlo
  Quick finds the best quality that fits. PNGs are quantized properly,
  not just re-saved. Camera and GPS metadata can be removed in the same
  step.
- **Resize** — Fit, Fill (crop) or Stretch, quick scale presets that apply
  per image in a batch, exact dimensions with aspect-ratio lock, and a
  live preview of the resulting size.
- **Inspect details** — dimensions, colour, DPI, camera settings, date,
  GPS location, animation frames, TIFF pages, icon sizes and embedded
  colour profiles. Copy the details, the image at full size (PNG +
  bitmap on the clipboard), or the file itself. **Remove photo data**
  saves clean copies without camera or location data — for every
  selected image at once, if you selected several.

Select many images at once and everything works as a batch, with real
progress, cancellation, and an honest report of what succeeded and what
did not. When it finishes you can open the result, show it in its folder,
or delete exactly the copies just made — originals are never touched,
and outputs never overwrite existing files (`photo (1).png`,
`photo (2).png`, …). Phone photos are rotated the right way up
automatically. You can also drop images — or a folder of images — onto
any Veqlo Quick window, and it remembers your last choices and your
last destination folder (always shown, with a one-click reset to
"same folder as the original").

Anything a copy would change is said before you commit: an animated
GIF/WebP/APNG keeps its first frame only, a multi-page TIFF keeps every
page in TIFF copies (other formats keep the first page), a multi-size
ICO uses its largest entry, and a photo with an embedded colour profile
is saved as standard sRGB.

The interface is a calm native sheet — grouped lists, one sober accent,
a floating action bar — that follows your Windows light/dark theme,
high-contrast theme and transparency setting, scales cleanly from
100% to 200% display scaling, and is fully usable with the keyboard
and a screen reader.

### HEIC and AVIF

iPhone HEIC photos and AVIF images open through the Windows codec, when
it is installed: Microsoft's free **HEIF Image Extensions** and
**AV1 Video Extension** from the Microsoft Store. Without them, Veqlo
Quick still tells you the photo's size and exactly what to install —
it never crashes or pretends. Copies are saved as JPG, PNG or WebP;
Veqlo Quick cannot save HEIC/AVIF, and it says so instead of faking it.
SVG is a vector drawing, not a photo, so it gets a plain explanation
rather than a broken conversion.

## Install

Download `VeqloQuickSetup.exe` and run it. It installs per-user (no admin
needed) to `%LocalAppData%\Programs\Veqlo Quick` and registers:

1. the modern Windows 11 right-click menu (sparse package), and
2. the classic Explorer menu as a fallback (Windows 10, or
   "Show more options" on Windows 11).

You can uncheck either during setup. Uninstall from Windows Settings →
Apps, like any other program.

> **Honest note:** the installer is not code-signed yet, so Windows
> SmartScreen may warn you the first time. Also, registering the modern
> Windows 11 menu from an unsigned package can require Developer Mode or
> sideloading to be enabled; if that registration fails, setup tells you
> and the classic menu still works.

## Command line

Everything also works headless, for scripts and automation:

```powershell
VeqloQuick.exe convert  --headless --to webp --quality 80 --input photo.jpg
VeqloQuick.exe compress --headless --target-kb 500 --input photo.jpg
VeqloQuick.exe resize   --headless --width 800 --height 600 --fit fit --input photo.jpg
VeqloQuick.exe inspect  --headless --input photo.jpg
VeqloQuick.exe strip    --headless --input photo.jpg
```

Exit code `0` means everything worked, `1` means at least one file
failed, `2` means bad arguments. Created file paths are printed, one per
line. `--input` can be repeated; `--output-dir`, `--keep-metadata`,
`--flatten-alpha`, `--prevent-upscale` and `--no-auto-swap` are also
available.

## Privacy

- 100% local. No network calls, no telemetry, no account, no ads.
  (The only link in the app is veqlo.me in Inspect and the installer,
  and it only opens your browser when you click it.)
- No background service or tray app. Veqlo Quick only runs while its
  small window is open.
- Converted, compressed and resized copies do not carry over EXIF/GPS
  metadata (compress can keep it if you turn the privacy switch off).

## Build from source

Requirements: Windows 10/11 x64, .NET Framework 4.8 (ships with Windows),
and MinGW-w64 `g++` (for example MSYS2 with `ucrt64\bin` on your PATH).

```powershell
.\scripts\build.ps1
```

This generates the icon, builds `package\VeqloQuick.exe`,
`package\VeqloQuickShell.dll`, the test runners, and the standalone
`VeqloQuickSetup.exe` with the payload embedded.

Run the tests:

```powershell
.\tests\ComprehensiveEngineTests.exe
.\tests\TestComInterface.exe .\package\VeqloQuickShell.dll
.\tests\TestHeadlessCli.ps1
```

CI (GitHub Actions, Windows) builds everything and runs the same tests on
every push and pull request, and uploads the installer as an artifact.
(The workflow definition is in `docs/ci-workflow.yml`; move it to
`.github/workflows/ci.yml` to enable it.)

## How it works

| Piece | Tech | Job |
| --- | --- | --- |
| `src/app` | C# / WPF (.NET Framework 4.8) | The four mini windows + image engine |
| `src/shell-extension` | C++ COM (`IExplorerCommand`) | Windows 11 modern context menu |
| `package/AppxManifest.xml` | Sparse package | Registers the modern menu |
| `installer/VeqloQuickSetup.cs` | C# / WPF | Standalone installer/uninstaller |
| `package/cwebp.exe`, `dwebp.exe` | Google libwebp | WebP encode/decode |

WebP support uses Google's official `cwebp`/`dwebp` tools, bundled in the
package folder.

## Limitations

- Windows only (x64). The classic menu covers Windows 10; the modern
  top-level menu needs Windows 11.
- Animated images (GIF, animated WebP, APNG) keep their first frame in
  copies; the window warns you first. Multi-page TIFFs keep every page
  in TIFF copies, resize and privacy-clean included.
- HEIC/AVIF need Microsoft's free codec extensions (see above) and
  cannot be saved, only opened and converted. SVG is not supported.
- GIF copies use a 256-colour palette with on/off transparency, like
  every GIF. Wide-gamut photos are saved as standard sRGB.
- The installer is unsigned for now (see the note above).

## License

Not decided yet — ask the owner before reusing this code. The bundled
`cwebp.exe`/`dwebp.exe` are Google's libwebp tools under their own license.
