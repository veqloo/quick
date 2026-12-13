# Changelog

## 1.3.0 — Apple sheet

### Compatibility (same 1.3.0, before release)
- **GIF is a real format now**: open, convert to/from, resize, compress
  and privacy-clean. Animated GIF/WebP/APNG are detected with their
  frame count and the window warns that copies keep the first frame.
- **HEIC/AVIF open through the Windows codec** (Microsoft's free HEIF
  Image Extensions / AV1 Video Extension) and convert to JPG/PNG/WebP.
  Without the codec, Inspect still reads the dimensions from the file
  and explains in plain words what to install. Saving HEIC/AVIF is
  refused honestly, never faked. SVG gets a plain explanation too.
- **Multi-page TIFFs keep every page** in TIFF convert, compress,
  resize and privacy-clean; other formats keep the first page, and
  the window says which before you commit.
- **Multi-size ICOs use their largest entry** (PNG and classic DIB
  entries with mask transparency), list their sizes in Inspect, and
  written ICOs carry the standard Windows sizes
  (256/128/64/48/32/24/16 plus the source size).
- **DPI and long paths**: the app and installer now ship a manifest
  with PerMonitorV2 DPI awareness (no more blurry bitmap scaling at
  125–200%) and long-path awareness; windows fit the work area and
  scroll instead of running off small or heavily scaled screens.
- **High contrast and reduced transparency** follow Windows: system
  colours only, solid surfaces, no glass. Keyboard and screen-reader
  names/live announcements cover every state.
- Embedded colour profiles are reported in Inspect (copies are sRGB).
  Read-only folders, locked files, full disks and over-long paths get
  plain human errors before any work is done; very long file names
  are trimmed honestly so copies always fit Windows limits.
- Explorer menus (modern and classic) now also cover GIF, JFIF, HEIC,
  HEIF and AVIF.

### Added
- **For web** compress preset: quality 82 plus camera/location data
  removed, explained on screen and fully changeable.
- **Delete the copies just made** on the done screen — undo that only
  ever touches the new copies, never the originals.
- Inspect: **copy file**, copy image at full size as PNG + bitmap
  (never silently shrunk), and **remove photo data from all selected
  images** at once with an honest per-file report.
- Drag & drop accepts folders (images directly inside them) and
  explains itself when a drop contains no images.
- The last destination folder is remembered, always shown, and reset
  to "same folder as the original" in one click. Same-format converts
  are named `photo_converted.png`.
- Headless CLI: `strip` action, `--to gif`, and inspect notes.
- A quiet Veqlo corner: "simple software is a right" on the done
  screen, in Inspect and in the installer, with veqlo.me as the only
  link, only where it is natural. Still zero telemetry, accounts
  or network calls in the app itself.


A proper Apple-style sheet: system-grey grouped background, white
inset groups with hairlines, native segmented control and switch,
pill buttons, translucent material footer and one sober accent
(system blue). No garish colours, no gradients. See
`docs/design-system.md`.

### Changed
- Every window (Convert, Compress, Resize, Inspect, batch/progress,
  empty/error/success states) and the installer share the same
  grouped-sheet language, light and dark following Windows.
- 28px bold titles, 15px body, uppercase section labels, file group
  with a 56px photo thumbnail.
- Apple behaviour (apple-design skill by Emil Kowalski, MIT): real
  interruptible springs, feedback on pointer-down, sliding segmented
  indicator, physical switch, slider with rubber-band ends, gentle
  window entrance, reduced motion respected.
- Liquid glass footer bar (app and installer) that costs almost
  nothing: translucent fill, specular top edge and a layered static
  shadow drawn as plain rounded rects. No backdrop blur, no
  DropShadowEffect re-rendering on every press. See
  `docs/design-system.md` for what was deliberately not used.

### Fixed
- Closing the installer (Esc or the X) during an install killed it
  halfway through copying files. It now refuses until it finishes.
- The segmented pill slid outside its track for custom values
  (Compress quality between presets, Resize without quick scale).
  It now hides when nothing is selected, and it animates again in
  Convert/Compress instead of snapping.
- Dragging the quality slider queued a full size-estimate encode per
  tick. Estimates are now truly debounced: only the final value is
  computed.
- Cancelling a batch and then closing could leave the window
  impossible to close. "Back" after failures now retries only the
  files that failed, and a finished batch no longer says "Cancelled".
- Inspect could be closed or navigated mid-strip/copy; Enter/Esc in
  a text field could start or abort the operation; the switch knob
  and slider thumb could stay deformed after a cancelled press.
- Windows light/dark flips now update the installer live too, and
  the switch track, focus ring and glass bar follow the theme.
- The PNG size estimate in Convert promised a quantized size while
  the real conversion is lossless. Estimates now encode exactly the
  way the real operation does.

## 1.2.0 — quality pass

### Fixed
- The app did not compile from source (`FolderBrowserDialog` without a
  WinForms reference). Replaced with the modern Windows folder picker.
- "Done"/"Close" buttons re-ran the operation before closing (handler
  accumulation). All windows now use a single state machine.
- Compressing BMP/ICO/TIFF could produce a file whose content did not
  match its extension (e.g. JPEG bytes in a `.bmp`). Output format is now
  always the real format, verified by signature before saving.
- PNG "compression" did nothing; it now quantizes to an indexed palette
  below 95% quality.
- Compress retry reused a temp path opened with `CreateNew` and crashed.
- Target-size compression created and deleted candidate files in the
  user's folder and could silently miss the limit; it now searches in
  temp files and fails honestly when the limit is unreachable.
- Inspect could strip metadata from the previous file after a load error.
- Escape/closing during a batch killed the process mid-file; closing now
  cancels cleanly between files.
- One bad file aborted the whole batch and hid the successes.
- Installer ignored its own integration checkboxes, failed on reinstall
  (zip extraction without overwrite), uninstalled the default folder even
  for custom installs, and its Finish button restarted the install.
- Shell extension icon pointed at a non-existent DLL resource; huge
  selections overflowed the command line; enumerator Clone lost position.
- Renamed/corrupt files were trusted by extension; signatures are truth.
- EXIF orientation was ignored (sideways phone photos) and GPS data was
  claimed in the UI but never parsed. Both work now.
- Resize file names lied about the output size after Fit/swap/upscale.
- `cwebp`/`dwebp` timeouts were ignored and could hang or crash.

### Added
- Apple-inspired UI across all windows and the installer: pill buttons,
  soft cards, segmented controls, switches, thumbnails, live light/dark,
  visible keyboard focus, full keyboard operation.
- Real per-file progress with cancellation and partial-success reports.
- Honest size estimates from actually encoding the first image.
- Headless CLI mode with exit codes for scripts and automation.
- Remembered choices per action, drag & drop onto any window, copy image
  to clipboard, GPS privacy warning in Inspect.
- Generated app icon, real Windows CI with engine/COM/CLI tests.

### Repo
- Proper README, `.gitignore`, changelog, version 1.2.0 everywhere,
  `veqlo.com` → `veqlo.me`, dead WinForms UI and stray test files removed,
  fake "simulated" test scripts replaced with tests of the real binary.
